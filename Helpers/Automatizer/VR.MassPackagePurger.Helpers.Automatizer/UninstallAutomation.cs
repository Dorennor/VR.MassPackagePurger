/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's UninstallHandler; the daemon ends when the
    program that started it is gone.
*/

using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;

using FlaUI.Core;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    public sealed class UninstallAutomation : IUninstallAutomation, IDisposable
    {
        public const string DaemonPipeName = "UninstallAutomatizerDaemon";

        private readonly ITextProvider texts;
        private readonly AutomationCommandLine commandLine;
        private readonly WindowAutomation windows;
        private readonly ConcurrentDictionary<int, Task> watched = new();
        private volatile bool isAborted;
        private AutomationUpdate? lastUpdate;

        public UninstallAutomation(IReadOnlyList<string> args, ITextProvider texts)
        {
            this.texts = texts;
            this.commandLine = AutomationCommandLine.Parse(args, texts);
            this.windows = new(texts);
        }

        public event EventHandler<AutomationUpdate>? Updated;

        public bool IsDaemon => this.commandLine.IsDaemon;

        public string Target => this.commandLine.Target;

        public bool HideUninstallerWindows
        {
            get => this.windows.HideWindows;
            set => this.windows.HideWindows = value;
        }

        public int ExitCode { get; private set; }

        public void Start()
        {
            if (this.commandLine.Error.Length > 0)
            {
                this.ExitCode = AutomationExitCodes.BadArguments;
                this.Report(AutomationUpdateKind.Failed, this.commandLine.Error);

                return;
            }

            var work = this.RunUninstaller;

            if (this.IsDaemon)
                work = this.RunDaemon;

            new Thread(() => work()) { Name = "Automation", IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
        }

        public void Abort()
        {
            this.isAborted = true;
        }

        public void Dispose()
        {
            this.windows.Dispose();
        }

        private void RunUninstaller()
        {
            try
            {
                this.windows.RunNsis(this.Target, this.ReportProgress);
                this.Report(AutomationUpdateKind.Succeeded, this.texts.Get("Automation_Done"));
            }
            catch (AutomationException ex)
            {
                this.ExitCode = AutomationExitCodes.Failed;

                if (this.commandLine.KillOnFail)
                    Kill(ex.Process);

                this.Report(AutomationUpdateKind.Failed, string.Format(this.texts.Get("Automation_Failed"), ex.Message));
            }
        }

        /// <summary>
        /// Reads process ids (one per line) from the core until "stop" or until the core is gone.
        /// </summary>
        private void RunDaemon()
        {
            this.Report(AutomationUpdateKind.Progress, this.texts.Get("Automation_Daemon"));

            try
            {
                using var server = new NamedPipeServerStream(DaemonPipeName, PipeDirection.In);
                using var reader = new StreamReader(server);
                server.WaitForConnection();

                while (reader.ReadLine() is { } line && !this.isAborted)
                {
                    if (line.Equals("stop", StringComparison.OrdinalIgnoreCase))
                        break;

                    if (int.TryParse(line, out var processId))
                        this.Watch(processId);
                }

                this.Report(AutomationUpdateKind.Succeeded, this.texts.Get("Automation_Done"));
            }
            catch (IOException ex)
            {
                this.ExitCode = AutomationExitCodes.Failed;
                this.Report(AutomationUpdateKind.Failed, string.Format(this.texts.Get("Automation_Failed"), ex.Message));
            }
        }

        private void Watch(int processId)
        {
            if (this.watched.TryGetValue(processId, out var running) && !running.IsCompleted)
                return;

            // The system processes and this helper itself are never clicked.
            if (processId <= 4 || processId == Environment.ProcessId)
                return;

            this.watched[processId] = Task.Run(() => this.RunWatched(processId));
        }

        private void RunWatched(int processId)
        {
            try
            {
                using var app = Application.Attach(processId);
                this.windows.Run(app, this.ReportProgress);
            }
            catch (Exception ex)
            {
                // One uninstaller that can't be clicked through; the core still watches it and the daemon goes on.
                AppLog.For(typeof(UninstallAutomation)).LogWarning(ex, "Process {ProcessId} can't be clicked through", processId);
                this.Report(AutomationUpdateKind.Progress, string.Format(this.texts.Get("Automation_Failed"), ex.Message));
            }
        }

        private static void Kill(Process? process)
        {
            try
            {
                process?.Kill(true);
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException)
            {
                // Already ended, or protected.
            }
        }

        private void ReportProgress(string message)
        {
            if (this.isAborted)
                throw new OperationCanceledException(this.texts.Get("Automation_Stopped"));

            this.Report(AutomationUpdateKind.Progress, message);
        }

        private void Report(AutomationUpdateKind kind, string message)
        {
            var update = new AutomationUpdate(kind, message);

            if (update == this.lastUpdate)
                return;

            this.lastUpdate = update;
            this.Updated?.Invoke(this, update);
        }
    }
}
