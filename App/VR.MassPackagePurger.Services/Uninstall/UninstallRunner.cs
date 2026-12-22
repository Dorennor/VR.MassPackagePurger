using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Services.Uninstall
{
    /// <summary>
    /// Starts an <see cref="UninstallRun"/> with the options from <see cref="UninstallSettings"/>.
    /// </summary>
    public class UninstallRunner : IUninstallRunner
    {
        private readonly AppSettings settings;
        private readonly IProcessRunner processes;
        private readonly ILoggerFactory loggers;

        public UninstallRunner(AppSettings settings, IProcessRunner processes, ILoggerFactory loggers)
        {
            this.settings = settings;
            this.processes = processes;
            this.loggers = loggers;
        }

        public IUninstallSession Start(IReadOnlyList<UninstallRequest> requests)
        {
            var items = new List<UninstallTaskItem>();
            var options = this.settings.Uninstall;

            foreach (var (app, wantQuiet) in requests)
            {
                var entry = app.Entry;
                var state = UninstallState.Waiting;

                if (!entry.IsValid)
                    state = UninstallState.Invalid;
                else if (entry.IsProtected && !options.IgnoreBcuProtection)
                    state = UninstallState.Protected;

                items.Add(new(app, new UninstallJob(entry, wantQuiet && entry.QuietUninstallPossible, state)));
            }

            var logger = this.loggers.CreateLogger<UninstallRunner>();

            // The whole confirmed list, also what is skipped: a job only logs itself once it runs.
            foreach (var item in items)
                logger.LogInformation("Confirmed: {App} ({Key}), {State}", item.App.Name, item.App.Key, item.State);

            // Several at a time when allowed, but never two that show their own windows.
            var maxAtOnce = 1;

            if (options.RunConcurrently)
                maxAtOnce = options.MaxConcurrent;

            var runOptions = new UninstallRunOptions
            {
                Simulate = options.Simulate,
                EndStuck = options.KillStuckQuiet,
                RetryFailed = options.RetryFailedQuiet,
                ClickThrough = options.UseClickThroughDaemon,
                OneLoudAtATime = options.OneLoudAtATime,
                MaxAtOnce = maxAtOnce,
            };
            var clickThrough = new ClickThroughHelper(HelperPrograms.OfThisApp, this.processes, this.loggers.CreateLogger<ClickThroughHelper>());
            var jobs = items.Select(item => item.Job).ToList();
            var run = new UninstallRun(jobs, runOptions, this.processes, clickThrough, this.loggers.CreateLogger<UninstallRun>());
            var session = new UninstallSession(run, items);
            run.Start();

            return session;
        }
    }
}
