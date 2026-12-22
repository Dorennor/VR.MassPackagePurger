using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.Security;
using System.Text;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Saves;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Native.Shell;
using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Services.Leftovers
{
    /// <summary>
    /// Leftover search and removal with the protected-folder filter in front of both.
    /// </summary>
    public class LeftoverService : ILeftoverService
    {
        private readonly ConcurrentDictionary<AppEntry, AppTraces> remembered = [];
        private readonly ILeftoverSearch search;
        private readonly IAppPlaces places;
        private readonly ISaveList saveList;
        private readonly ISaveListUpdater saveListUpdater;
        private readonly ILeftoverActions actions;
        private readonly IProtectedPaths protectedPaths;
        private readonly AppPaths appPaths;
        private readonly AppSettings settings;
        private readonly TimeProvider timeProvider;
        private readonly ITextProvider texts;
        private readonly ILogger<LeftoverService> logger;

        public LeftoverService(ILeftoverSearch search, IAppPlaces places, ISaveList saveList, ISaveListUpdater saveListUpdater, ILeftoverActions actions,
            IProtectedPaths protectedPaths, AppPaths appPaths, AppSettings settings, TimeProvider timeProvider, ITextProvider texts, ILogger<LeftoverService> logger)
        {
            this.logger = logger;
            this.search = search;
            this.places = places;
            this.saveList = saveList;
            this.saveListUpdater = saveListUpdater;
            this.actions = actions;
            this.texts = texts;
            this.protectedPaths = protectedPaths;
            this.appPaths = appPaths;
            this.settings = settings;
            this.timeProvider = timeProvider;
        }

        public Task RememberAsync(IReadOnlyList<InstalledApp> targets)
        {
            return Task.Run(() =>
            {
                var programFiles = this.GetProgramFiles();

                foreach (var entry in targets.Select(app => app.Entry))
                    this.remembered[entry] = this.ReadTraces(entry, programFiles);
            });
        }

        public Task<LeftoverSearchResult> FindAsync(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps,
            IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            return Task.Run(async () =>
            {
                if (this.settings.Leftovers.UseSaveList)
                {
                    progress?.Report(new(this.texts.Get("Leftovers_SaveListUpdate"), null, 0, 0));
                    await this.saveListUpdater.UpdateAsync(cancellationToken);
                }

                return this.Find(targets, allApps, progress, cancellationToken);
            }, cancellationToken);
        }

        public Task<LeftoverSearchResult> FindOrphansAsync(IReadOnlyList<InstalledApp> allApps, OrphanLocations locations, CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                var programFiles = this.GetProgramFiles();
                var installed = this.CreateInstalled(allApps.Select(app => app.Entry), programFiles);

                return this.ToResult(this.search.FindOrphans(installed, locations, programFiles, cancellationToken));
            }, cancellationToken);
        }

        public Task<LeftoverRemovalResult> RemoveAsync(IReadOnlyList<LeftoverItem> items, bool backupRegistry, bool permanently, IProgress<CatalogProgress>? progress,
            CancellationToken cancellationToken)
        {
            return Task.Run(() => this.Remove(items, backupRegistry, permanently, progress, cancellationToken), cancellationToken);
        }

        public bool TryOpen(LeftoverItem item)
        {
            try
            {
                this.actions.Open(item.Leftover);

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or Win32Exception or SecurityException)
            {
                this.logger.LogWarning(ex, "{Location} can't be opened", item.Location);

                return false;
            }
        }

        /// <summary>
        /// The program folders the user added.
        /// </summary>
        private IReadOnlyList<string> GetProgramFiles()
        {
            return [.. this.settings.Scan.CustomProgramFolders.Where(Directory.Exists)];
        }

        private string DescribeReasons(LeftoverScore score)
        {
            var builder = new StringBuilder();

            foreach (var record in score.Records)
            {
                if (record.Reason is not { } reason)
                    continue;

                var sign = string.Empty;

                if (record.Change > 0)
                    sign = "+";

                var text = this.texts.Get("Leftover_Reason_" + reason);

                if (!string.IsNullOrEmpty(record.Detail))
                    text += ": " + record.Detail;

                builder.AppendLine(CultureInfo.InvariantCulture, $"{sign}{record.Change}  {text}");
            }

            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// Commands first (they may need the files), then startup entries and services, then files and registry.
        /// </summary>
        private static int GetRemovalOrder(LeftoverKind kind)
        {
            if (kind == LeftoverKind.Command)
                return 0;

            if (kind == LeftoverKind.Startup)
                return 1;

            return 2;
        }

        private LeftoverSearchResult Find(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps,
            IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            var programFiles = this.GetProgramFiles();
            var targetEntries = targets.Select(app => app.Entry).ToHashSet();
            var removed = this.AddSaves([.. targetEntries.Select(entry => KeyValuePair.Create(entry, this.CreateRemoved(entry, programFiles)))], programFiles);

            // Apps that are still installed: what they use gets a lower score. A second entry of a removed app is gone with it.
            var remaining = this.CreateInstalled(allApps.Select(app => app.Entry)
                .Where(entry => !targetEntries.Contains(entry) && (string.IsNullOrEmpty(entry.RegistryPath) || entry.RegKeyStillExists())), programFiles);

            var found = this.search.Find(removed, remaining, programFiles,
                step => progress?.Report(new(this.GetText(step.Category), step.AppName, step.Current, step.Total)), cancellationToken);

            return this.ToResult(found);
        }

        private IReadOnlyList<LeftoverApp> AddSaves(IReadOnlyList<KeyValuePair<AppEntry, LeftoverApp>> known, IReadOnlyList<string> programFiles)
        {
            if (!this.settings.Leftovers.UseSaveList)
                return [.. known.Select(pair => pair.Value)];

            var saves = this.saveList.FindPlaces(this.appPaths.SaveListPath, [.. known.Select(pair => pair.Value)]);
            var apps = new List<LeftoverApp>();

            foreach (var (entry, app) in known)
            {
                if (saves.TryGetValue(app, out var found))
                    apps.Add(LeftoverAppFactory.Create(entry, programFiles, new([.. app.Places, .. found], app.Signer, app.InstalledAt, app.ProgramNames)));
                else
                    apps.Add(app);
            }

            return apps;
        }

        /// <summary>
        /// With what was read before the uninstall, or now when nothing ran: the app may still be there.
        /// </summary>
        private LeftoverApp CreateRemoved(AppEntry entry, IReadOnlyList<string> programFiles)
        {
            if (!this.remembered.TryRemove(entry, out var known))
                known = this.ReadTraces(entry, programFiles);

            return LeftoverAppFactory.Create(entry, programFiles, known);
        }

        /// <summary>
        /// With the places they name, so that these are not taken for leftovers.
        /// </summary>
        private IReadOnlyList<LeftoverApp> CreateInstalled(IEnumerable<AppEntry> entries, IReadOnlyList<string> programFiles)
        {
            return this.AddSaves([.. entries
                .AsParallel()
                .AsOrdered()
                .Select(entry => KeyValuePair.Create(entry, this.CreateInstalled(entry, programFiles)))], programFiles);
        }

        private LeftoverApp CreateInstalled(AppEntry entry, IReadOnlyList<string> programFiles)
        {
            var app = LeftoverAppFactory.Create(entry, programFiles);

            return LeftoverAppFactory.Create(entry, programFiles, new(this.places.ReadData(app), InstalledAt: GetCreationTime(app.InstallLocation), ProgramNames: ProgramNames.Read(app)));
        }

        private AppTraces ReadTraces(AppEntry entry, IReadOnlyList<string> programFiles)
        {
            var app = LeftoverAppFactory.Create(entry, programFiles);

            return new(this.places.Read(app), AppCertificates.ReadSigner(entry), GetCreationTime(app.InstallLocation), ProgramNames.Read(app));
        }

        private static DateTime? GetCreationTime(string? folder)
        {
            if (!Directory.Exists(folder))
                return null;

            return Directory.GetCreationTimeUtc(folder);
        }

        private string GetText(LeftoverCategory category)
        {
            return this.texts.Get("Leftover_Cat_" + category);
        }

        private LeftoverSearchResult ToResult(IEnumerable<Leftover> found)
        {
            var kept = new List<Leftover>();
            var skipped = new List<string>();

            foreach (var leftover in found)
            {
                if (leftover.Score.Confidence == LeftoverConfidence.Bad && !this.settings.Leftovers.ShowRisky)
                    continue;

                if (leftover is FileSystemLeftover && this.protectedPaths.IsProtected(leftover.Location, out var reason))
                {
                    skipped.Add($"{leftover.Location} ({reason})");

                    continue;
                }

                kept.Add(leftover);
            }

            var sorted = kept.AsParallel().Select(this.CreateItem).AsSequential().OrderBy(item => item.AppName, StringComparer.CurrentCultureIgnoreCase)
                .ThenByDescending(item => item.Score)
                .ThenBy(item => item.Location, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new(sorted, skipped);
        }

        private LeftoverItem CreateItem(Leftover leftover)
        {
            var category = this.GetText(leftover.Category);
            var size = 0L;
            var isPermanent = false;

            // Orphans belong to no app: they are grouped by where they were found.
            var group = leftover.App?.Name ?? category;

            if (leftover is { HoldsGameSaves: true, App: not null })
                group = string.Format(CultureInfo.CurrentCulture, this.texts.Get("Leftovers_SavesOf"), group);

            if (leftover is FileSystemLeftover file)
            {
                size = LeftoverSize.Get(file.Item);
                isPermanent = !RecycleBin.CanHold(file.Location, size);
            }

            return new(leftover)
            {
                AppName = group,
                Category = category,
                Reasons = this.DescribeReasons(leftover.Score),
                Size = size,
                IsPermanent = isPermanent,
            };
        }

        private LeftoverRemovalResult Remove(IReadOnlyList<LeftoverItem> items, bool backupRegistry, bool permanently, IProgress<CatalogProgress>? progress,
            CancellationToken cancellationToken)
        {
            var stamp = this.timeProvider.GetLocalNow().ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            var backupRoot = this.appPaths.BackupsDirectory;
            if (!string.IsNullOrWhiteSpace(this.settings.Leftovers.BackupDirectory))
                backupRoot = this.settings.Leftovers.BackupDirectory;

            var backupDirectory = string.Empty;

            if (backupRegistry)
                backupDirectory = Directory.CreateDirectory(Path.Combine(backupRoot, stamp)).FullName;

            var ordered = items.OrderBy(item => GetRemovalOrder(item.Kind)).ToList();
            var failed = new List<string>();
            var removed = 0;
            var recycledSizes = new List<KeyValuePair<string, long>>();
            var deletedSizes = new List<KeyValuePair<string, long>>();

            for (var index = 0; index < ordered.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var item = ordered[index];
                progress?.Report(new(this.texts.Get("Leftovers_Removing"), item.Location, index, ordered.Count));

                // Checked again here: settings may have changed since the search, and a marker may have appeared.
                if (item.Leftover is FileSystemLeftover && this.protectedPaths.IsProtected(item.Location, out var reason))
                {
                    failed.Add($"{item.Location}: {string.Format(CultureInfo.CurrentCulture, this.texts.Get("Leftovers_Protected"), reason)}");

                    continue;
                }

                try
                {
                    // Files go to the Recycle Bin and need no backup. An item that can't be backed up is not removed.
                    if (backupRegistry)
                        this.actions.Backup(item.Leftover, backupDirectory);

                    if (!this.settings.Uninstall.Simulate)
                        this.actions.Remove(item.Leftover, permanently && item.IsPermanent);

                    removed++;

                    if (item.IsPermanent && !this.settings.Uninstall.Simulate)
                        deletedSizes.Add(new(item.Location, item.Size));
                    else if (!this.settings.Uninstall.Simulate)
                        recycledSizes.Add(new(item.Location, item.Size));

                    this.logger.LogInformation("Leftover removed: {Location}, simulated: {IsSimulated}", item.Location, this.settings.Uninstall.Simulate);
                }
                catch (LeftoverRemovalException ex)
                {
                    this.logger.LogWarning("Leftover not removed: {Reason}", ex.Message);
                    failed.Add($"{item.Location}: {this.texts.Get("Leftovers_" + ex.Problem)}");
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    this.logger.LogWarning(ex, "Leftover not removed: {Location}", item.Location);
                    failed.Add($"{item.Location}: {ex.Message}");
                }
            }

            return new(removed, failed, backupDirectory, LeftoverSize.Sum(recycledSizes), LeftoverSize.Sum(deletedSizes));
        }
    }
}