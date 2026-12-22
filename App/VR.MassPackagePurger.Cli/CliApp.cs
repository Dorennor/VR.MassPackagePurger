using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Interfaces.Lists;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Cli
{
    /// <summary>
    /// BCU-console's commands on our core.
    /// </summary>
    public sealed partial class CliApp
    {
        private readonly AppSettings settings;
        private readonly IAppCatalog catalog;
        private readonly IAppExporter exporter;
        private readonly IUninstallListService lists;
        private readonly IUninstallRunner runner;
        private readonly ILeftoverService leftovers;
        private readonly IUninstallHooks hooks;

        public CliApp(AppSettings settings, IAppCatalog catalog, IAppExporter exporter, IUninstallListService lists, IUninstallRunner runner,
            ILeftoverService leftovers, IUninstallHooks hooks)
        {
            this.settings = settings;
            this.catalog = catalog;
            this.exporter = exporter;
            this.lists = lists;
            this.runner = runner;
            this.leftovers = leftovers;
            this.hooks = hooks;
        }

        public Task<int> RunAsync(CliOptions options)
        {
            var output = new CliOutput(options.Format is not null && options.Command == CliArguments.List, options.Verbose);

            if (options.Command == CliArguments.List)
                return this.ListAsync(options, output);

            if (options.Command == CliArguments.Export)
                return this.ExportAsync(options, output);

            return this.UninstallAsync(options, output);
        }

        /// <summary>
        /// Everything the GUI lists, Windows updates included (the scan sources of the settings decide).
        /// </summary>
        private async Task<IReadOnlyList<InstalledApp>> ScanAsync(CliOutput output)
        {
            output.Line("Looking for applications...");
            var progress = new SyncProgress<CatalogProgress>(step => output.Detail(step.Message + " " + step.Detail));
            var updates = this.catalog.LoadWindowsUpdatesAsync(CancellationToken.None);
            var apps = await this.catalog.LoadAsync(progress, CancellationToken.None);
            var all = apps.Concat(await updates).OrderBy(app => app.Name, StringComparer.InvariantCultureIgnoreCase).ToList();
            output.Line($"Found {all.Count} applications.");

            return all;
        }
    }
}