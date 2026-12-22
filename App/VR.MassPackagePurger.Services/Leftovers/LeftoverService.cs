using System.ComponentModel;
using System.Globalization;
using System.Security;
using System.Text;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;

namespace VR.MassPackagePurger.Services.Leftovers
{
    /// <summary>
    /// Leftover search and removal with the protected-folder filter in front of both.
    /// </summary>
    public class LeftoverService : ILeftoverService
    {
        private readonly ILeftoverSearch search;
        private readonly ILeftoverActions actions;
        private readonly IProtectedPaths protectedPaths;
        private readonly AppPaths appPaths;
        private readonly AppSettings settings;
        private readonly TimeProvider timeProvider;
        private readonly ITextProvider texts;
        private readonly ILogger<LeftoverService> logger;

        public LeftoverService(ILeftoverSearch search, ILeftoverActions actions, IProtectedPaths protectedPaths, AppPaths appPaths, AppSettings settings,
            TimeProvider timeProvider, ITextProvider texts, ILogger<LeftoverService> logger)
        {
            this.logger = logger;
            this.search = search;
            this.actions = actions;
            this.texts = texts;
            this.protectedPaths = protectedPaths;
            this.appPaths = appPaths;
            this.settings = settings;
            this.timeProvider = timeProvider;
        }

        public Task<LeftoverSearchResult> FindAsync(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps,
            IProgress<CatalogProgress>? progress, CancellationToken cancellationToken)
        {
            return Task.Run(() => this.Find(targets, allApps, progress, cancellationToken), cancellationToken);
        }

        public Task<LeftoverSearchResult> FindOrphansAsync(IReadOnlyList<InstalledApp> allApps, OrphanLocations locations, CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                var programFiles = this.GetProgramFiles();
                var installed = allApps.Select(app => LeftoverAppFactory.Create(app.Entry, programFiles)).ToList();

                return this.ToResult(this.search.FindOrphans(installed, locations, programFiles, cancellationToken));
            }, cancellationToken);
        }

        public Task<LeftoverRemovalResult> RemoveAsync(IReadOnlyList<LeftoverItem> items, bool backupRegistry, IProgress<CatalogProgress>? progress,
            CancellationToken cancellationToken)
        {
            return Task.Run(() => this.Remove(items, backupRegistry, progress, cancellationToken), cancellationToken);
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

                builder.AppendLine(CultureInfo.InvariantCulture, $"{sign}{record.Change}  {this.texts.Get("Leftover_Reason_" + reason)}");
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
            var removed = targetEntries.Select(entry => LeftoverAppFactory.Create(entry, programFiles)).ToList();

            // Apps that are still installed: what they use gets a lower score. A second entry of a removed app is gone with it.
            var remaining = allApps
                .Select(app => app.Entry)
                .Where(entry => !targetEntries.Contains(entry) && (string.IsNullOrEmpty(entry.RegistryPath) || entry.RegKeyStillExists()))
                .Select(entry => LeftoverAppFactory.Create(entry, programFiles))
                .ToList();

            var found = this.search.Find(removed, remaining, programFiles,
                step => progress?.Report(new(this.GetText(step.Category), step.AppName, step.Current, step.Total)), cancellationToken);

            return this.ToResult(found);
        }

        private string GetText(LeftoverCategory category)
        {
            return this.texts.Get("Leftover_Cat_" + category);
        }

        private LeftoverSearchResult ToResult(IEnumerable<Leftover> found)
        {
            var items = new List<LeftoverItem>();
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

                var category = this.GetText(leftover.Category);

                items.Add(new(leftover)
                {
                    // Orphans belong to no app: they are grouped by where they were found.
                    AppName = leftover.App?.Name ?? category,
                    Category = category,
                    Reasons = this.DescribeReasons(leftover.Score),
                });
            }

            var sorted = items.OrderBy(item => item.AppName, StringComparer.CurrentCultureIgnoreCase)
                .ThenByDescending(item => item.Score)
                .ThenBy(item => item.Location, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new(sorted, skipped);
        }

        private LeftoverRemovalResult Remove(IReadOnlyList<LeftoverItem> items, bool backupRegistry, IProgress<CatalogProgress>? progress,
            CancellationToken cancellationToken)
        {
            var stamp = this.timeProvider.GetLocalNow().ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            var backupRoot = this.appPaths.BackupsDirectory;
            if (!string.IsNullOrWhiteSpace(this.settings.Leftovers.BackupDirectory))
                backupRoot = this.settings.Leftovers.BackupDirectory;

            var backupDirectory = Path.Combine(backupRoot, stamp);
            Directory.CreateDirectory(backupDirectory);

            var ordered = items.OrderBy(item => GetRemovalOrder(item.Kind)).ToList();
            var failed = new List<string>();
            var removed = 0;

            for (var index = 0; index < ordered.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var item = ordered[index];
                progress?.Report(new(this.texts.Get("Leftovers_Removing"), item.Location, index, ordered.Count));

                // Checked again here: settings may have changed since the search, and a marker may have appeared.
                if (item.Leftover is FileSystemLeftover && this.protectedPaths.IsProtected(item.Location, out var reason))
                {
                    failed.Add($"{item.Location}: protected ({reason})");

                    continue;
                }

                try
                {
                    // Files go to the Recycle Bin and need no backup. An item that can't be backed up is not removed.
                    if (backupRegistry)
                        this.actions.Backup(item.Leftover, backupDirectory);

                    if (!this.settings.Uninstall.Simulate)
                        this.actions.Remove(item.Leftover);

                    removed++;
                    this.logger.LogInformation("Leftover removed: {Location}, simulated: {IsSimulated}", item.Location, this.settings.Uninstall.Simulate);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    this.logger.LogWarning(ex, "Leftover not removed: {Location}", item.Location);
                    failed.Add($"{item.Location}: {ex.Message}");
                }
            }

            return new(removed, failed, backupDirectory);
        }
    }
}