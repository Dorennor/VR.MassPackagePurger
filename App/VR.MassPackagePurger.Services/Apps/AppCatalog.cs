using System.Diagnostics;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Properties;
using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// What the app scan finds, as <see cref="InstalledApp"/>.
    /// </summary>
    public class AppCatalog : IAppCatalog
    {
        private const string InstallDateValueName = "InstallDate";

        private readonly IAppScanner scanner;
        private readonly IReadOnlyList<IAppSource> sources;
        private readonly IInstallDateResolver installDateResolver;
        private readonly AppSettings settings;
        private readonly ILogger<AppCatalog> logger;

        public AppCatalog(IAppScanner scanner, IEnumerable<IAppSource> sources, IInstallDateResolver installDateResolver, AppSettings settings,
            ILogger<AppCatalog> logger)
        {
            this.logger = logger;
            this.scanner = scanner;
            this.sources = [.. sources];
            this.installDateResolver = installDateResolver;
            this.settings = settings;
        }

        public Task<IReadOnlyList<InstalledApp>> LoadAsync(IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            return Task.Run(() => this.Load(progress, cancellationToken), cancellationToken);
        }

        /// <summary>
        /// Slow, so on their own: the list is already there while they are read.
        /// </summary>
        public Task<IReadOnlyList<InstalledApp>> LoadWindowsUpdatesAsync(CancellationToken cancellationToken)
        {
            if (!this.settings.Scan.WindowsUpdates)
                return Task.FromResult<IReadOnlyList<InstalledApp>>([]);

            var source = this.sources.Single(candidate => candidate.Kind == AppSourceKind.WindowsUpdates);

            return Task.Run(() => this.ReadWindowsUpdates(source), cancellationToken);
        }

        public Task<FolderAppsResult> FindInFoldersAsync(IReadOnlyList<InstalledApp> allApps, IReadOnlyList<string> folders)
        {
            return Task.Run(() => this.FindInFolders(allApps, folders));
        }

        /// <summary>
        /// The Windows Update service fails in many ways; the rest of the list is still complete then.
        /// </summary>
        private IReadOnlyList<InstalledApp> ReadWindowsUpdates(IAppSource source)
        {
            try
            {
                return [.. source.Read().Select(this.Map)];
            }
            catch (Exception ex)
            {
                this.logger.LogSkippedPart(Localisation.Progress_AppStores_WinUpdates, ex);

                return [];
            }
        }

        private IReadOnlyList<InstalledApp> Load(IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            var watch = Stopwatch.StartNew();
            var entries = this.scanner.Scan(this.CreateOptions(), new ScanProgressRelay(progress), cancellationToken);
            this.logger.LogInformation("[Timing] The scan found {Count} entries in {Milliseconds} ms", entries.Count, watch.ElapsedMilliseconds);

            return [.. entries.Select(this.Map)];
        }

        private AppScanOptions CreateOptions()
        {
            var scan = this.settings.Scan;
            var uninstall = this.settings.Uninstall;

            return new()
            {
                Registry = scan.Registry,
                Folders = scan.Drives,
                DetectProgramFolders = scan.AutoDetectProgramFolders,
                RemovableDrives = scan.ScanRemovableDrives,
                ProgramFolders = [.. scan.CustomProgramFolders.Where(Directory.Exists)],
                Sources = [.. this.sources.Select(source => source.Kind).Where(this.IsEnabled)],
                ClickThrough = uninstall.ClickThroughUninstallers,
                EndStuck = uninstall.KillStuckClickThrough,
            };
        }

        /// <summary>
        /// Windows updates are read on their own: see <see cref="LoadWindowsUpdatesAsync"/>.
        /// </summary>
        private bool IsEnabled(AppSourceKind kind)
        {
            var scan = this.settings.Scan;

            switch (kind)
            {
                case AppSourceKind.Chocolatey:
                    return scan.Chocolatey;

                case AppSourceKind.Oculus:
                    return scan.Oculus;

                case AppSourceKind.Scoop:
                    return scan.Scoop;

                case AppSourceKind.Tweaks:
                    return scan.PreDefined;

                case AppSourceKind.Steam:
                    return scan.Steam;

                case AppSourceKind.StoreApps:
                    return scan.StoreApps;

                case AppSourceKind.WindowsFeatures:
                    return scan.WindowsFeatures;

                default:
                    return false;
            }
        }

        private FolderAppsResult FindInFolders(IReadOnlyList<InstalledApp> allApps, IReadOnlyList<string> folders)
        {
            var options = this.CreateOptions();
            var known = allApps.Select(app => app.Entry).ToList();
            var apps = new List<InstalledApp>();
            var empty = new List<string>();

            foreach (var folder in folders)
            {
                var registered = allApps.Where(app => TargetFolders.IsInside(folder, app.InstallLocation)).ToList();

                if (registered.Count > 0)
                {
                    apps.AddRange(registered.Where(app => !apps.Contains(app)));

                    continue;
                }

                var found = this.scanner.ScanFolder(folder, known, options);

                if (found.Count == 0)
                    empty.Add(folder);

                apps.AddRange(found.Select(this.Map));
            }

            return new(apps, empty);
        }

        private InstalledApp Map(AppEntry entry)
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

        private static List<AutostartInfo> GetAutostart(AppEntry entry)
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

            return size.Kilobytes * 1024;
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
                using var key = RegistryPath.TryOpen(registryPath);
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