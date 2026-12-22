/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Trace settings Windows makes for programs that use its network code: "app_RASAPI32", "app_RASMANCS".
    /// </summary>
    internal sealed class TracingFinder : ILeftoverFinder
    {
        private readonly string tracingKey;

        public TracingFinder(string tracingKey)
        {
            this.tracingKey = tracingKey;
        }

        public static string DefaultKey => @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Tracing";

        public LeftoverCategory Category => LeftoverCategory.Tracing;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            using var key = RegistryPath.TryOpen(this.tracingKey);
            var names = (key?.GetSubKeyNames() ?? []).Where(name => name.LastIndexOf('_') > 0).ToList();

            return app => this.Find(context, app, names);
        }

        private List<Leftover> Find(SearchContext context, LeftoverApp app, IReadOnlyList<string> names)
        {
            var programs = app.Executables.Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var named = new List<KeyValuePair<Leftover, string>>();
            var found = new List<Leftover>();

            foreach (var name in names)
            {
                var program = name[..name.LastIndexOf('_')];
                var records = NameScorer.Score(app, program);
                var isOwnProgram = programs.Contains(program) && app.InstallLocation is not null;

                if (records.Count == 0 && !isOwnProgram)
                    continue;

                var leftover = new RegistryKeyLeftover($"{this.tracingKey}\\{name}", app, this.Category);
                leftover.Score.Add(records);
                found.Add(leftover);

                if (records.Count > 0)
                    named.Add(new(leftover, program));

                if (isOwnProgram)
                    leftover.Score.Add(Scores.PointsToApp);
            }

            NameScorer.LowerSimilarNames(app, context.Installed, named);

            return found;
        }
    }
}
