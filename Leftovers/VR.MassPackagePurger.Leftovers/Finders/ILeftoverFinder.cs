/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// Finds one category of leftovers. A finder keeps nothing between searches.
    /// </summary>
    internal interface ILeftoverFinder
    {
        LeftoverCategory Category { get; }

        /// <summary>
        /// Reads what is the same for all apps once, and returns the search for a single app.
        /// </summary>
        Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context);
    }
}
