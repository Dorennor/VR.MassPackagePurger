/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// The app as a source of the Application event log: named after it, with its message file in its folder.
    /// </summary>
    internal sealed class EventLogFinder : ILeftoverFinder
    {
        private readonly string logKey;

        public EventLogFinder(string logKey)
        {
            this.logKey = logKey;
        }

        public static string DefaultKey => @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application";

        public LeftoverCategory Category => LeftoverCategory.EventLog;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var sources = this.ReadSources();

            return app =>
            {
                if (FolderPath.Normalize(app.InstallLocation) is not { } location)
                    return [];

                return sources
                    .Where(source => source.Value.Any(file => FolderPath.IsInside(location, file)) && NameMatcher.GetDistance(app, source.Key) <= NameMatcher.Contained)
                    .Select(source => this.Create(context, app, source.Key, source.Value));
            };
        }

        /// <summary>
        /// Name and message files (normalized) of each source.
        /// </summary>
        private List<KeyValuePair<string, IReadOnlyList<string>>> ReadSources()
        {
            var sources = new List<KeyValuePair<string, IReadOnlyList<string>>>();
            using var log = RegistryPath.TryOpen(this.logKey);

            foreach (var name in log?.GetSubKeyNames() ?? [])
            {
                using var source = RegistryPath.TryOpen($"{this.logKey}\\{name}");
                var files = source?.GetText("EventMessageFile")?.Split(';').Select(FolderPath.Normalize).OfType<string>().ToList();

                if (files is { Count: > 0 })
                    sources.Add(new(name, files));
            }

            return sources;
        }

        private RegistryKeyLeftover Create(SearchContext context, LeftoverApp app, string name, IReadOnlyList<string> files)
        {
            var leftover = new RegistryKeyLeftover($"{this.logKey}\\{name}", app, this.Category);
            leftover.Score.Add(Scores.ExactName);

            if (files.Any(file => context.IsPathOfOther(file, app)))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }
    }
}
