using System.Diagnostics;
using System.Reflection;

using Klocman.IO;
using Klocman.Tools;

using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Factory.InfoAdders;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Helpers;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Services
{
    /// <summary>
    /// App list from the BCU core (<see cref="ApplicationUninstallerFactory"/>), mapped to <see cref="InstalledApp"/>.
    /// </summary>
    public class BcuAppCatalog : IAppCatalog
    {
        private const string InstallDateValueName = "InstallDate";

        // Directory and registry work is IO-bound: on NVMe more threads per drive than BCU's 2 pay off.
        private const int MaxThreadsPerDrive = 8;

        private readonly IInstallDateResolver installDateResolver;
        private readonly AppPaths appPaths;
        private readonly AppSettings settings;
        private readonly IReadOnlyList<IStartupSource> startupSources;

        public BcuAppCatalog(IInstallDateResolver installDateResolver, AppPaths appPaths, AppSettings settings, IEnumerable<IStartupSource> startupSources)
        {
            this.startupSources = [.. startupSources];
            this.settings = settings;
            this.installDateResolver = installDateResolver;
            this.appPaths = appPaths;
        }

        public Task<IReadOnlyList<InstalledApp>> LoadAsync(IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            // The BCU factory is synchronous and slow (it starts helper processes), so it runs off the UI thread.
            return Task.Run(() => this.Load(progress, cancellationToken), cancellationToken);
        }

        private IReadOnlyList<InstalledApp> Load(IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            this.ConfigureCore();

            // BCU reports each step's time through Trace ("[Performance] ..."); Logs\scan.log keeps the last scan.
            Directory.CreateDirectory(this.appPaths.LogsDirectory);
            using var log = new TextWriterTraceListener(Path.Combine(this.appPaths.LogsDirectory, "scan.log"));
            Trace.Listeners.Add(log);
            var stopwatch = Stopwatch.StartNew();
            var lastStep = string.Empty;

            try
            {
                var entries = ApplicationUninstallerFactory.GetUninstallerEntries(report =>
                {
                    // BCU has no cancellation; an exception from the callback is how its own UI stops the scan.
                    cancellationToken.ThrowIfCancellationRequested();

                    if (report.Message is { } step && step != lastStep)
                    {
                        Trace.WriteLine($"[Timing] {stopwatch.ElapsedMilliseconds} ms: {step}");
                        lastStep = step;
                    }

                    progress?.Report(new(report.Message ?? string.Empty, report.Inner?.Message, report.CurrentCount, report.TotalCount));
                }, this.startupSources);

                Trace.WriteLine($"[Timing] BCU scan: {stopwatch.ElapsedMilliseconds} ms, {entries.Count} entries");
                stopwatch.Restart();

                var apps = new List<InstalledApp>(entries.Count);

                foreach (var entry in entries)
                    apps.Add(this.Map(entry));

                Trace.WriteLine($"[Timing] Mapping: {stopwatch.ElapsedMilliseconds} ms");

                return apps;
            }
            finally
            {
                Trace.Flush();
                Trace.Listeners.Remove(log);
            }
        }

        private void ConfigureCore()
        {
            var scan = this.settings.Scan;
            UninstallToolsGlobalConfig.ScanRegistry = scan.Registry;
            UninstallToolsGlobalConfig.ScanDrives = scan.Drives;
            UninstallToolsGlobalConfig.ScanPreDefined = scan.PreDefined;
            UninstallToolsGlobalConfig.ScanSteam = scan.Steam;
            UninstallToolsGlobalConfig.ScanStoreApps = scan.StoreApps;
            UninstallToolsGlobalConfig.ScanWinFeatures = scan.WindowsFeatures;
            UninstallToolsGlobalConfig.ScanChocolatey = scan.Chocolatey;
            UninstallToolsGlobalConfig.ScanScoop = scan.Scoop;
            UninstallToolsGlobalConfig.ScanOculus = scan.Oculus;
            UninstallToolsGlobalConfig.AutoDetectCustomProgramFiles = scan.AutoDetectProgramFolders;
            UninstallToolsGlobalConfig.AutoDetectScanRemovable = scan.ScanRemovableDrives;
            UninstallToolsGlobalConfig.CustomProgramFiles = [.. scan.CustomProgramFolders.Where(Directory.Exists)];

            var uninstall = this.settings.Uninstall;
            UninstallToolsGlobalConfig.QuietAutomatization = uninstall.ClickThroughUninstallers;
            UninstallToolsGlobalConfig.QuietAutomatizationKillStuck = uninstall.KillStuckClickThrough;
            UninstallToolsGlobalConfig.UseQuietUninstallDaemon = uninstall.UseClickThroughDaemon;

            // No cache: every scan reads the real state (a cached size or path can be stale after an update).
            UninstallToolsGlobalConfig.EnableAppInfoCache = false;
            SetMaxThreadsPerDrive();
            // Windows updates: see LoadWindowsUpdatesAsync.
            UninstallToolsGlobalConfig.ScanWinUpdates = false;
        }

        public Task<IReadOnlyList<InstalledApp>> LoadWindowsUpdatesAsync(CancellationToken cancellationToken)
        {
            if (!this.settings.Scan.WindowsUpdates)
                return Task.FromResult<IReadOnlyList<InstalledApp>>([]);

            return Task.Run<IReadOnlyList<InstalledApp>>(() =>
            {
                this.ConfigureCore();

                return [.. new WindowsUpdateFactory().GetUninstallerEntries(null).Select(this.Map)];
            }, cancellationToken);
        }

        /// <summary>
        /// BCU keeps this limit in an internal class, so it is set by reflection; if a BCU update renames it, its default stays.
        /// </summary>
        private static void SetMaxThreadsPerDrive()
        {
            var helpers = typeof(ApplicationUninstallerFactory).Assembly.GetType("UninstallTools.Factory.FactoryThreadedHelpers");
            var field = helpers?.GetField("MaxThreadsPerDrive", BindingFlags.Public | BindingFlags.Static);
            field?.SetValue(null, MaxThreadsPerDrive);
        }

        public Task<FolderAppsResult> FindInFoldersAsync(IReadOnlyList<InstalledApp> allApps, IReadOnlyList<string> folders)
        {
            return Task.Run(() => this.FindInFolders(allApps, folders));
        }

        private FolderAppsResult FindInFolders(IReadOnlyList<InstalledApp> allApps, IReadOnlyList<string> folders)
        {
            this.ConfigureCore();

            var apps = new List<InstalledApp>();
            var empty = new List<string>();
            var existing = allApps.Select(app => app.Entry).Where(entry => !string.IsNullOrEmpty(entry.InstallLocation)).ToList();
            var infoAdder = new InfoAdderManager();

            foreach (var folder in folders)
            {
                var registered = allApps.Where(app => TargetFolders.IsInside(folder, app.InstallLocation)).ToList();

                if (registered.Count > 0)
                {
                    apps.AddRange(registered.Where(app => !apps.Contains(app)));

                    continue;
                }

                var created = DirectoryFactory.TryCreateFromDirectory(new DirectoryInfo(folder), existing).ToList();

                if (created.Count == 0)
                {
                    empty.Add(folder);

                    continue;
                }

                foreach (var entry in created)
                {
                    infoAdder.AddMissingInformation(entry);
                    apps.Add(this.Map(entry));
                }
            }

            return new(apps, empty);
        }

        private InstalledApp Map(ApplicationUninstallerEntry entry)
        {
            var (rawDate, keyWriteTime) = ReadInstallDateValues(entry.RegistryPath);
            var date = this.installDateResolver.Resolve(entry.InstallDate, rawDate, entry.UninstallerFullFilename, entry.InstallLocation,
                keyWriteTime);

            return new(entry)
            {
                Name = entry.DisplayName,
                Publisher = entry.Publisher ?? string.Empty,
                Version = entry.DisplayVersion ?? string.Empty,
                InstallDate = date.Date,
                InstallDateSource = date.Source,
                InstallDateHasTime = date.HasTime,
                SizeBytes = GetSizeBytes(entry.EstimatedSize),
                Source = AppSourceMapper.Map(entry.UninstallerKind, entry.IsOrphaned, entry.IsRegistered, entry.UninstallString),
                InstallLocation = entry.InstallLocation ?? string.Empty,
                UninstallString = entry.UninstallString ?? string.Empty,
                QuietUninstallString = entry.QuietUninstallString ?? string.Empty,
                RegistryPath = entry.RegistryPath ?? string.Empty,
                Is64Bit = entry.Is64Bit == MachineType.X64 || entry.Is64Bit == MachineType.ARM64,
                IsProtected = entry.IsProtected,
                IsSystemComponent = entry.SystemComponent,
                IsUpdate = entry.IsUpdate,
                IsRegistered = entry.IsRegistered,
                HasStartupEntries = entry.HasStartups,
                AboutUrl = entry.AboutUrl ?? string.Empty,
                AboutUri = entry.GetAboutUri(),
                TrimmedName = entry.DisplayNameTrimmed ?? string.Empty,
                InstallSource = entry.InstallSource ?? string.Empty,
                ModifyPath = ModifyCommand.Normalize(entry.ModifyPath),
                UninstallerLocation = entry.UninstallerLocation ?? string.Empty,
                DisplayIcon = entry.DisplayIcon ?? string.Empty,
                Comment = entry.Comment ?? string.Empty,
                ProductCode = GetProductCode(entry.BundleProviderKey),
                UninstallerKind = UninstallerKindNames.Get(entry.UninstallerKind),
                IsValid = entry.IsValid,
                IsOrphaned = entry.IsOrphaned,
                IsWebBrowser = entry.IsWebBrowser,
                IsTweak = entry.IsScriptTweak,
                Architecture = GetArchitecture(entry.Is64Bit),
                StartupEntryCount = entry.StartupEntries?.Count ?? 0,
                EnabledStartupEntryCount = entry.StartupEntries?.Count(startup => startup.IsEnabled) ?? 0,
                Autostart = GetAutostart(entry),
            };
        }

        private static List<AutostartInfo> GetAutostart(ApplicationUninstallerEntry entry)
        {
            if (entry.StartupEntries is not { } startups)
                return [];

            return [.. startups.Select(startup => new AutostartInfo(startup.Name, startup.Kind, startup.LocationPath, startup.Command, startup.IsEnabled))];
        }

        private static string GetArchitecture(MachineType type)
        {
            switch (type)
            {
                case MachineType.X64:
                    return "x64";

                case MachineType.X86:
                    return "x86";

                case MachineType.ARM64:
                    return "ARM64";

                default:
                    return string.Empty;
            }
        }

        private static string GetProductCode(Guid code)
        {
            if (code == Guid.Empty)
                return string.Empty;

            return code.ToString("B").ToUpperInvariant();
        }

        private static long? GetSizeBytes(FileSize size)
        {
            if (size == FileSize.Empty)
                return null;

            return size.GetKbSize() * 1024;
        }

        /// <summary>
        /// The raw InstallDate value and when the uninstall key was last written (gives the install time of day).
        /// </summary>
        private static (string? Raw, DateTime? KeyWriteTime) ReadInstallDateValues(string? registryPath)
        {
            if (string.IsNullOrEmpty(registryPath))
                return (null, null);

            try
            {
                using var key = RegistryTools.OpenRegistryKey(registryPath, false, true);
                if (key is null)
                    return (null, null);

                return (key.GetValue(InstallDateValueName) as string, RegistryKeyTimes.GetLastWriteTime(key));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
            {
                return (null, null);
            }
        }
    }
}