/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Properties;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// One app in an <see cref="UninstallRun"/>.
    /// </summary>
    public sealed class UninstallJob
    {
        private static readonly TimeSpan SimulationTime = TimeSpan.FromSeconds(2.5);
        private static readonly TimeSpan Round = TimeSpan.FromSeconds(1);

        private readonly Lock gate = new();
        private volatile Stop stop;
        private bool wasRetried;
        private volatile bool wasRemovedByHand;

        public UninstallJob(AppEntry app, bool isQuiet, UninstallState state = UninstallState.Waiting)
        {
            this.App = app;
            this.IsQuiet = isQuiet;
            this.State = state;
        }

        private enum Stop
        {
            No,

            /// <summary>
            /// Its uninstaller goes on alone.
            /// </summary>
            Leave,

            Kill,
        }

        /// <summary>
        /// Raised on the thread that changed the state.
        /// </summary>
        public event EventHandler? Changed;

        public AppEntry App { get; }

        /// <summary>
        /// Its place in the run, from 1.
        /// </summary>
        public int Number { get; internal set; }

        public bool IsQuiet { get; private set; }

        public UninstallState State { get; private set; }

        public string? Error { get; private set; }

        public bool IsRunning => this.State == UninstallState.Uninstalling;

        internal bool IsOpen => this.State is UninstallState.Waiting or UninstallState.Uninstalling or UninstallState.Paused;

        /// <summary>
        /// A waiting one is not started, for a running one nobody waits any more. A running MSI can only be killed: Windows
        /// Installer does one thing at a time, so the others would have to wait for it anyway.
        /// </summary>
        public void Skip()
        {
            lock (this.gate)
            {
                if (this.IsRunning && this.App.UninstallerKind != UninstallerType.Msiexec)
                    this.stop = Stop.Leave;
            }

            this.SkipWaiting();
        }

        /// <summary>
        /// Ends the uninstaller and everything it started.
        /// </summary>
        public void Kill()
        {
            lock (this.gate)
            {
                if (this.IsRunning)
                    this.stop = Stop.Kill;
            }

            this.SkipWaiting();
        }

        /// <summary>
        /// Queues it once more, this time with its own window.
        /// </summary>
        public bool RunAgain()
        {
            lock (this.gate)
            {
                if (this.State is not (UninstallState.Waiting or UninstallState.Failed or UninstallState.Skipped))
                    return false;

                this.IsQuiet = false;
                this.Error = null;
                this.State = UninstallState.Waiting;
            }

            this.Changed?.Invoke(this, EventArgs.Empty);

            return true;
        }

        public void Pause()
        {
            this.Move(UninstallState.Waiting, UninstallState.Paused);
        }

        public void Resume()
        {
            this.Move(UninstallState.Paused, UninstallState.Waiting);
        }

        /// <summary>
        /// The user removed the app by hand.
        /// </summary>
        public void MarkRemoved()
        {
            lock (this.gate)
            {
                if (!this.IsOpen)
                    return;

                if (this.IsRunning)
                {
                    this.wasRemovedByHand = true;
                    this.stop = Stop.Leave;

                    if (this.App.UninstallerKind == UninstallerType.Msiexec)
                        this.stop = Stop.Kill;

                    return;
                }

                this.State = UninstallState.Completed;
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Not started yet: it won't be.
        /// </summary>
        internal void SkipWaiting()
        {
            lock (this.gate)
            {
                if (this.State is not (UninstallState.Waiting or UninstallState.Paused))
                    return;

                this.State = UninstallState.Skipped;
                this.Error = Localisation.ManagerError_Skipped;
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Uninstalls on a thread of its own; it keeps the program alive until the uninstaller ends.
        /// </summary>
        internal void Start(IProcessRunner processes, IClickThrough clickThrough, UninstallRunOptions options)
        {
            lock (this.gate)
            {
                if (this.State != UninstallState.Waiting)
                    return;

                this.stop = Stop.No;
                this.Error = null;
                this.State = UninstallState.Uninstalling;
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
            new Thread(() => this.Work(processes, clickThrough, options)) { Name = "Uninstall " + this.Number }.Start();
        }

        private void Work(IProcessRunner processes, IClickThrough clickThrough, UninstallRunOptions options)
        {
            var logger = AppLog.For(typeof(UninstallJob));
            var state = UninstallState.Failed;
            string? error;
            logger.LogInformation("Uninstalling {App}, quiet: {IsQuiet}, simulated: {IsSimulated}", this.App.DisplayName, this.IsQuiet, options.Simulate);

            try
            {
                (state, error) = this.Uninstall(processes, clickThrough, options);
            }
            catch (Exception ex)
            {
                // One broken uninstaller must not end the program or the run.
                logger.LogError(ex, "Uninstalling {App} failed", this.App.DisplayName);
                error = ex.Message;
            }

            logger.LogInformation("Uninstalling {App} ended: {State} {Error}", this.App.DisplayName, state, error);

            lock (this.gate)
            {
                this.State = state;
                this.Error = error;
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
        }

        private (UninstallState State, string? Error) Uninstall(IProcessRunner processes, IClickThrough clickThrough, UninstallRunOptions options)
        {
            if (RemovalCheck.IsAlreadyGone(this.App, this.IsQuiet))
                return (UninstallState.Completed, null);

            var isQuiet = this.IsQuiet && this.App.QuietUninstallPossible;
            var start = UninstallStart.Create(this.App, isQuiet);

            if (options.Simulate)
            {
                Thread.Sleep(SimulationTime);

                return (UninstallState.Completed, null);
            }

            var watch = new ProcessWatch(processes, this.App);
            using var uninstaller = processes.Start(start);

            // Windows handed the command to a program that was already running.
            if (uninstaller is null)
                return this.GetResult(ExitCodeResult.Removed, 0, isQuiet, options);

            if (isQuiet)
                LowerPriority(uninstaller);

            watch.Add(uninstaller);

            if (!this.WaitForEnd(watch, clickThrough, isQuiet, options))
                return (UninstallState.Failed, Localisation.UninstallError_UninstallerTimedOut);

            if (this.wasRemovedByHand)
                return (UninstallState.Completed, null);

            if (this.stop != Stop.No)
                return (UninstallState.Skipped, Localisation.ManagerError_Skipped);

            var exitCode = uninstaller.ExitCode;

            return this.GetResult(ExitCodes.Read(this.App.UninstallerKind, exitCode, isQuiet), exitCode, isQuiet, options);
        }

        /// <summary>
        /// False when it hung and was ended.
        /// </summary>
        private bool WaitForEnd(ProcessWatch watch, IClickThrough clickThrough, bool isQuiet, UninstallRunOptions options)
        {
            var stall = new StallCheck(TimeProvider.System, Round);
            var clicked = new HashSet<int>();

            // Our own helpers and console programs have nothing to click. After a failed try the user may want to see it.
            var isClicked = isQuiet && !this.wasRetried && !UninstallStart.IsCommandLineTool(this.App)
                && !UninstallStart.GetQuietCommand(this.App)!.Contains(AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase);

            while (this.stop == Stop.No && watch.Refresh())
            {
                if (isClicked)
                    clickThrough.Watch(watch.GetIdsWithWindow().Where(clicked.Add));

                if (!isQuiet || !options.EndStuck)
                {
                    Thread.Sleep(Round);
                }
                else if (stall.IsStuck(watch.Running))
                {
                    watch.KillAll();

                    return false;
                }
            }

            if (this.stop == Stop.Kill)
                watch.KillAll();

            return true;
        }

        private (UninstallState State, string? Error) GetResult(ExitCodeResult result, int exitCode, bool isQuiet, UninstallRunOptions options)
        {
            switch (result)
            {
                case ExitCodeResult.Removed when !RemovalCheck.IsStillInstalled(this.App):
                    return (UninstallState.Completed, null);

                // Nobody can cancel a quiet run, so there it is a failure.
                case ExitCodeResult.Removed when isQuiet:
                    return (UninstallState.Failed, "The uninstaller reported success, but the application is still installed.");

                case ExitCodeResult.Removed:
                case ExitCodeResult.Cancelled:
                    return (UninstallState.Skipped, Localisation.ManagerError_Skipped);

                case ExitCodeResult.Failed when options.RetryFailed && !this.wasRetried:
                    this.wasRetried = true;

                    return (UninstallState.Waiting, ExitCodes.Describe(exitCode));

                default:
                    return (UninstallState.Failed, ExitCodes.Describe(exitCode));
            }
        }

        private static void LowerPriority(IRunningProcess process)
        {
            try
            {
                process.LowerPriority();
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // It ended already, or it is protected: fine.
            }
        }

        private void Move(UninstallState from, UninstallState to)
        {
            lock (this.gate)
            {
                if (this.State != from)
                    return;

                this.State = to;
            }

            this.Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}