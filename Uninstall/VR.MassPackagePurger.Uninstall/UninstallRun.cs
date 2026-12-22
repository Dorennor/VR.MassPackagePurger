/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// Uninstalls several apps in the given order, one or several at a time.
    /// </summary>
    public sealed class UninstallRun : IDisposable
    {
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(500);

        private readonly IProcessRunner processes;
        private readonly IClickThrough clickThrough;
        private readonly UninstallRunOptions options;
        private readonly AutoResetEvent wake = new(false);
        private readonly ILogger<UninstallRun> logger;
        private volatile bool isStopping;
        private volatile bool isFinished;

        public UninstallRun(IReadOnlyList<UninstallJob> jobs, UninstallRunOptions options, IProcessRunner processes, IClickThrough clickThrough,
            ILogger<UninstallRun> logger)
        {
            this.logger = logger;
            this.Jobs = jobs;
            this.options = options;
            this.processes = processes;
            this.clickThrough = clickThrough;

            for (var index = 0; index < jobs.Count; index++)
            {
                jobs[index].Number = index + 1;
                jobs[index].Changed += this.OnJobChanged;
            }
        }

        /// <summary>
        /// Raised from a worker thread when a job changed and when the run is over.
        /// </summary>
        public event EventHandler? Changed;

        public IReadOnlyList<UninstallJob> Jobs { get; }

        public bool IsFinished => this.isFinished;

        public void Start()
        {
            new Thread(this.Work) { Name = "Uninstall run" }.Start();
        }

        /// <summary>
        /// Starts no further ones; those that run now are waited for.
        /// </summary>
        public void StopAfterCurrent()
        {
            this.isStopping = true;
            this.wake.Set();
        }

        public void Dispose()
        {
            this.Changed = null;

            foreach (var job in this.Jobs)
                job.Changed -= this.OnJobChanged;
        }

        private void Work()
        {
            var isClicked = this.options.ClickThrough && !this.options.Simulate && this.Jobs.Any(job => job.IsQuiet);

            try
            {
                if (isClicked)
                    this.clickThrough.Start();

                while (this.Jobs.Any(job => job.IsOpen))
                {
                    if (this.isStopping)
                        this.SkipWaiting();
                    else
                        this.FindNext()?.Start(this.processes, this.clickThrough, this.options);

                    this.wake.WaitOne(CheckInterval);
                }
            }
            catch (Exception ex)
            {
                // Without this the whole program would end.
                this.logger.LogError(ex, "The uninstall run ended early");
                this.SkipWaiting();
            }
            finally
            {
                if (isClicked)
                    this.clickThrough.Stop();

                this.isFinished = true;
                this.Changed?.Invoke(this, EventArgs.Empty);
            }
        }

        private UninstallJob? FindNext()
        {
            var running = this.Jobs.Where(job => job.IsRunning).ToList();

            if (running.Count >= Math.Max(1, this.options.MaxAtOnce))
                return null;

            var isLoudBlocked = this.options.OneLoudAtATime && running.Any(job => !job.IsQuiet);
            var apps = running.Select(job => job.App).ToList();

            return this.Jobs.FirstOrDefault(job => job.State == UninstallState.Waiting
                && (job.IsQuiet || !isLoudBlocked)
                && Collisions.CanRunBeside(job.App, apps, this.processes));
        }

        private void SkipWaiting()
        {
            foreach (var job in this.Jobs)
                job.SkipWaiting();
        }

        private void OnJobChanged(object? sender, EventArgs e)
        {
            this.wake.Set();
            this.Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
