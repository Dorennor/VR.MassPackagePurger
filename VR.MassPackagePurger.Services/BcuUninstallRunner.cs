using UninstallTools;
using UninstallTools.Uninstaller;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Services
{
    /// <summary>
    /// Runs BCU's <see cref="BulkUninstallTask"/> with the options from <see cref="UninstallSettings"/>.
    /// </summary>
    public class BcuUninstallRunner : IUninstallRunner
    {
        private readonly AppSettings settings;
        private readonly IProcessRunner processes;

        public BcuUninstallRunner(AppSettings settings, IProcessRunner processes)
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
                var status = UninstallStatus.Waiting;

                if (!entry.IsValid)
                    status = UninstallStatus.Invalid;
                else if (entry.IsProtected && !this.settings.Uninstall.IgnoreBcuProtection)
                    status = UninstallStatus.Protected;

                var quiet = wantQuiet && entry.QuietUninstallPossible;
                items.Add(new(app, new BulkUninstallEntry(entry, quiet, status)));
            }

            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = options.UseClickThroughDaemon;
            var configuration = new BulkUninstallConfiguration(options.IgnoreBcuProtection, requests.Any(request => request.Quiet), options.Simulate,
                options.KillStuckQuiet, options.RetryFailedQuiet);
            var task = UninstallManager.CreateBulkUninstallTask([.. items.Select(item => item.Entry)], configuration, this.processes);

            // As BCU: several at a time when allowed, but never two that show their own windows.
            task.OneLoudLimit = options.OneLoudAtATime;
            task.ConcurrentUninstallerCount = 1;

            if (options.RunConcurrently)
                task.ConcurrentUninstallerCount = options.MaxConcurrent;

            var session = new BcuUninstallSession(task, items);
            task.Start();

            return session;
        }
    }
}