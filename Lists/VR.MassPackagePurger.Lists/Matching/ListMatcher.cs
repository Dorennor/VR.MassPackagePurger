/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.Lists.Matching
{
    /// <summary>
    /// Decides which apps a list selects: an exclude filter always wins, then any include filter is enough. A list with only
    /// exclude filters selects everything else, an empty one selects nothing.
    /// </summary>
    internal sealed class ListMatcher
    {
        private readonly bool isEnabled;
        private readonly IReadOnlyList<FilterMatcher> includes;
        private readonly IReadOnlyList<FilterMatcher> excludes;

        public ListMatcher(UninstallListDocument list)
        {
            this.isEnabled = list.Enabled;
            this.includes = Create(list, false);
            this.excludes = Create(list, true);
        }

        public bool IsSelected(AppEntry app)
        {
            if (!this.isEnabled || this.excludes.Any(filter => filter.Test(app) == true))
                return false;

            if (this.includes.Count == 0)
                return this.excludes.Count > 0;

            return this.includes.Any(filter => filter.Test(app) == true);
        }

        private static IReadOnlyList<FilterMatcher> Create(UninstallListDocument list, bool exclude)
        {
            return [.. list.Filters.Where(filter => filter.Exclude == exclude).Select(filter => new FilterMatcher(filter))];
        }
    }
}
