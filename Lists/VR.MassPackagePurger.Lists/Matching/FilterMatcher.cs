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
    /// Tests apps against one filter of a list.
    /// </summary>
    internal sealed class FilterMatcher
    {
        private readonly bool isEnabled;
        private readonly IReadOnlyList<ConditionMatcher> conditions;

        public FilterMatcher(ListFilter filter)
        {
            this.isEnabled = filter.Enabled;
            this.conditions = [.. filter.Conditions.Select(condition => new ConditionMatcher(condition))];
        }

        /// <summary>
        /// Whether every condition that can be decided matches; null when none can.
        /// </summary>
        public bool? Test(AppEntry app)
        {
            if (!this.isEnabled)
                return null;

            var results = this.conditions.Select(condition => condition.Test(app)).OfType<bool>().ToList();

            if (results.Count == 0)
                return null;

            return results.TrueForAll(result => result);
        }
    }
}
