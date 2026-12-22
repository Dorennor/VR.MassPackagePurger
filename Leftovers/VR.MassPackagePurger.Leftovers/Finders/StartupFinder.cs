/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// The app's autostart entries that are still there.
    /// </summary>
    internal sealed class StartupFinder : ILeftoverFinder
    {
        public LeftoverCategory Category => LeftoverCategory.Startup;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return Find;
        }

        private static IEnumerable<Leftover> Find(LeftoverApp app)
        {
            foreach (var entry in app.StartupEntries.Where(entry => entry.Exists()))
            {
                var leftover = new StartupLeftover(entry, app);
                leftover.Score.Add(Scores.StartupMatched);

                if (entry is RunEntry { IsRunOnce: true })
                    leftover.Score.Add(Scores.RunOnce);

                yield return leftover;
            }
        }
    }
}
