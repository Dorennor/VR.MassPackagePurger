using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Services
{
    /// <summary>
    /// Starts an <see cref="UninstallRun"/> with the options from <see cref="UninstallSettings"/>.
    /// </summary>
    public class UninstallRunner : IUninstallRunner
    {
        private readonly AppSettings settings;
        private readonly IProcessRunner processes;

        public UninstallRunner(AppSettings settings, IProcessRunner processes)
        {
            this.settings = settings;
            this.processes = processes;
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
            var clickThrough = new ClickThroughHelper(HelperPrograms.OfThisApp, this.processes);
            var run = new UninstallRun([.. items.Select(item => item.Job)], runOptions, this.processes, clickThrough);
            var session = new UninstallSession(run, items);
            run.Start();

            return session;
        }
    }
}
