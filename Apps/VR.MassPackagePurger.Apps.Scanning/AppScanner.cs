/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Globalization;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Apps.Matching;
using VR.MassPackagePurger.Apps.Properties;
using VR.MassPackagePurger.Apps.Sources.Folders;
using VR.MassPackagePurger.Apps.Sources.Registry;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Installer;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Apps.Scanning
{
    internal sealed class AppScanner : IAppScanner
    {
        // Mostly waiting for the drive: more at once than there are processors would not help, fewer would on an NVMe drive
        private const int ParallelApps = 8;

        private readonly IReadOnlyList<IAppSource> sources;
        private readonly IReadOnlyList<IStartupSource> startupSources;
        private readonly HelperPrograms helpers;
        private readonly ILogger<AppScanner> logger;

        public AppScanner(IEnumerable<IAppSource> sources, IEnumerable<IStartupSource> startupSources, HelperPrograms helpers, ILogger<AppScanner> logger)
        {
            this.logger = logger;
            this.sources = [.. sources];
            this.startupSources = [.. startupSources];
            this.helpers = helpers;
        }

        public IReadOnlyList<AppEntry> Scan(AppScanOptions options, IProgress<AppScanProgress>? progress, CancellationToken cancellationToken)
        {
            var steps = new ScanProgress(progress, this.logger, cancellationToken);
            var programFolders = new ProgramFolders(options.ProgramFolders);
            var details = new AppDetails(options, programFolders, this.helpers);

            steps.StartStep(Localisation.Progress_MSI);
            var storeApps = Task.Run(() => this.ReadSources(options, cancellationToken), cancellationToken);
            InstallerComponents.Reload();
            var products = InstallerProducts.GetAll().ToHashSet();

            steps.StartStep(Localisation.Progress_Registry);
            var apps = new List<AppEntry>();

            if (options.Registry)
                apps.AddRange(new RegisteredApps(products).Read(UninstallKeys.OfWindows, cancellationToken));

            steps.StartStep(Localisation.Progress_GatherUninstallerInfo);
            AddDetails(apps, details.AddReliable, steps, cancellationToken);

            steps.StartStep(Localisation.Progress_DriveScan);
            var folderApps = new List<AppEntry>();

            if (options.Folders)
            {
                foreach (var found in new AppFolders(options, programFolders, GetInstalledPrograms(products)).Search(apps, cancellationToken))
                    AppMerger.Merge(folderApps, found);
            }

            steps.StartStep(Localisation.Progress_AppStores);
            var fromSources = storeApps.GetAwaiter().GetResult();

            steps.StartStep(Localisation.Progress_Merging);
            AppMerger.Merge(apps, fromSources);
            // Last: a folder only says what the others don't
            AppMerger.Merge(apps, folderApps);

            steps.StartStep(Localisation.Progress_GeneratingInfo);
            AddDetails(
                apps,
                app =>
                {
                    details.AddAll(app);
                    app.IsValid = IsValid(app, products);
                },
                steps,
                cancellationToken);

            steps.StartStep(Localisation.Progress_Startup);
            StartupLinker.Link(apps, this.ReadStartupEntries(steps), programFolders);

            return apps;
        }

        public IReadOnlyList<AppEntry> ScanFolder(string folder, IReadOnlyCollection<AppEntry> known, AppScanOptions options)
        {
            var programFolders = new ProgramFolders(options.ProgramFolders);
            var details = new AppDetails(options, programFolders, this.helpers);
            var products = InstallerProducts.GetAll().ToHashSet();
            InstallerComponents.Reload();
            var apps = new AppFolders(options, programFolders, GetInstalledPrograms(products)).SearchFolder(folder, known);

            foreach (var app in apps)
            {
                details.AddAll(app);
                app.IsValid = IsValid(app, products);
            }

            return apps;
        }

        /// <summary>
        /// All at once, but joined in their fixed order, so the result is the same every time.
        /// </summary>
        private List<AppEntry> ReadSources(AppScanOptions options, CancellationToken cancellationToken)
        {
            var lists = this.sources
                .Where(source => options.Sources.Contains(source.Kind))
                .Select(source => Task.Run(() => this.ReadSource(source), cancellationToken))
                .ToList();
            var apps = new List<AppEntry>();

            foreach (var list in lists)
                AppMerger.Merge(apps, list.GetAwaiter().GetResult());

            return apps;
        }

        private IReadOnlyList<AppEntry> ReadSource(IAppSource source)
        {
            var watch = Stopwatch.StartNew();

            try
            {
                return source.Read();
            }
            catch (Exception ex)
            {
                this.logger.LogSkippedPart(GetName(source.Kind), ex);

                return [];
            }
            finally
            {
                this.logger.LogDebug("[Timing] Source {Source} took {Milliseconds} ms", source.Kind, watch.ElapsedMilliseconds);
            }
        }

        private List<StartupEntry> ReadStartupEntries(ScanProgress steps)
        {
            var entries = new List<StartupEntry>();

            foreach (var source in this.startupSources)
            {
                var name = GetName(source.Kind);
                steps.Report(name);

                try
                {
                    entries.AddRange(source.Read());
                }
                catch (Exception ex)
                {
                    this.logger.LogSkippedPart(name, ex);
                }
            }

            return entries;
        }

        private static void AddDetails(List<AppEntry> apps, Action<AppEntry> add, ScanProgress steps, CancellationToken cancellationToken)
        {
            var options = new ParallelOptions { MaxDegreeOfParallelism = ParallelApps, CancellationToken = cancellationToken };

            Parallel.ForEach(apps, options, app =>
            {
                steps.Report(app.DisplayName);
                add(app);
            });
        }

        private static HashSet<string> GetInstalledPrograms(IEnumerable<Guid> products)
        {
            return products
                .SelectMany(product => InstallerComponents.Current.GetFiles(product) ?? [])
                .Where(file => file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The uninstaller is there, or Windows can find it by its name.
        /// </summary>
        private static bool IsValid(AppEntry app, IReadOnlySet<Guid> products)
        {
            if (string.IsNullOrEmpty(app.UninstallerFullFilename))
                return false;

            if (File.Exists(app.UninstallerFullFilename) && Path.IsPathRooted(app.UninstallerFullFilename))
                return true;

            if (app.UninstallerKind == UninstallerType.Msiexec)
                return products.Contains(app.BundleProviderKey);

            return !Path.IsPathRooted(app.UninstallerFullFilename);
        }

        private static string GetName(AppSourceKind kind)
        {
            switch (kind)
            {
                case AppSourceKind.Chocolatey:
                    return Localisation.Progress_AppStores_Chocolatey;

                case AppSourceKind.Oculus:
                    return Localisation.Progress_AppStores_Oculus;

                case AppSourceKind.Scoop:
                    return Localisation.Progress_AppStores_Scoop;

                case AppSourceKind.Steam:
                    return Localisation.Progress_AppStores_Steam;

                case AppSourceKind.StoreApps:
                    return Localisation.Progress_AppStores_WinStore;

                case AppSourceKind.WindowsFeatures:
                    return Localisation.Progress_AppStores_WinFeatures;

                case AppSourceKind.WindowsUpdates:
                    return Localisation.Progress_AppStores_WinUpdates;

                default:
                    return Localisation.Progress_AppStores_Templates;
            }
        }

        private static string GetName(StartupKind kind)
        {
            switch (kind)
            {
                case StartupKind.ScheduledTask:
                    return Localisation.Startup_ShortName_Task;

                case StartupKind.BrowserHelper:
                    return Localisation.Startup_Shortname_BrowserHelper;

                case StartupKind.Service:
                    return Localisation.Startup_ShortName_Service;

                default:
                    return Localisation.StartupEntries;
            }
        }
    }
}
