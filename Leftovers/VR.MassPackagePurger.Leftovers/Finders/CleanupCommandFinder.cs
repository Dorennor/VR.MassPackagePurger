/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    internal sealed class CleanupCommandFinder : ILeftoverFinder
    {
        public LeftoverCategory Category => LeftoverCategory.CleanupCommand;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            return app => app.CleanupCommands.Select(command =>
            {
                var leftover = new CommandLeftover(command, app);
                leftover.Score.Add(Scores.PointsToApp, Scores.FromSource);

                return leftover;
            });
        }
    }
}
