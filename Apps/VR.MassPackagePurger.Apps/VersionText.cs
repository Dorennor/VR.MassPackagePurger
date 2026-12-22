/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics.CodeAnalysis;

namespace VR.MassPackagePurger.Apps
{
    public static class VersionText
    {
        /// <summary>
        /// "1, 2, 0, 5" is how old setups write 1.2.0.5.
        /// </summary>
        [return: NotNullIfNotNull(nameof(version))]
        public static string? Clean(string? version)
        {
            return version?
                .Replace(", ", ".", StringComparison.Ordinal)
                .Replace(". ", ".", StringComparison.Ordinal)
                .Replace(",", ".", StringComparison.Ordinal)
                .Trim();
        }
    }
}
