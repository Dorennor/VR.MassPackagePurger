/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Apps.Matching
{
    /// <summary>
    /// How surely two entries of different sources are the same app. Above 0: they are.
    /// </summary>
    public static class AppMatcher
    {
        private const int Certain = 100;

        public static int GetScore(AppEntry known, AppEntry other)
        {
            if (HaveSamePlace(known, other))
                return Certain;

            var score = 0;

            if (!string.IsNullOrEmpty(known.RatingId) && !string.IsNullOrEmpty(other.RatingId))
                score += Rate(known.RatingId == other.RatingId, 10, -5, 0);

            if (!string.IsNullOrEmpty(known.InstallLocation) && !string.IsNullOrEmpty(other.InstallLocation))
                score += Rate(ContainsText(known.InstallLocation, other.InstallLocation), -3, -8, 0);

            score += Rate(CompareMachines(known.Is64Bit, other.Is64Bit), 3, -5, 0);
            score += Rate(CompareDates(known.InstallDate, other.InstallDate), 5, -3, -1);
            score += Rate(CompareVersions(known.DisplayVersion, other.DisplayVersion), 5, -2, 0);
            score += Rate(CompareTexts(known.Publisher, other.Publisher), 5, -5, 0);

            // Installed from a setup inside the other one's folder
            if (string.IsNullOrEmpty(known.InstallLocation) && !string.IsNullOrEmpty(known.InstallSource) && other.InstallLocation is { Length: >= 5 })
                score += Rate(ContainsText(known.InstallSource, other.InstallLocation), 5, 0, 0);

            return score + ScoreNames(known, other);
        }

        private static bool HaveSamePlace(AppEntry known, AppEntry other)
        {
            if (PathText.AreEqual(known.InstallLocation, other.InstallLocation))
                return true;

            if (!string.IsNullOrEmpty(known.UninstallString) && PathText.AreEqual(known.UninstallString, other.UninstallString))
                return true;

            // A folder found on the drive belongs to the app whose uninstaller lies in it
            if (!other.IsOrphaned || string.IsNullOrEmpty(other.InstallLocation))
                return false;

            return NamesFolder(known.UninstallString, other.InstallLocation) || NamesFolder(known.UninstallerLocation, other.InstallLocation);
        }

        private static int ScoreNames(AppEntry known, AppEntry other)
        {
            var isSameName = CompareTexts(known.DisplayName, other.DisplayName);
            var score = Rate(isSameName, 8, -5, -2);

            if (isSameName != true)
                score += Rate(CompareTexts(known.DisplayNameTrimmed, other.DisplayNameTrimmed), 8, -5, -2);

            var name = known.DisplayNameTrimmed;

            if (name.Length < 5)
                name = known.DisplayName;

            return score + Rate(CompareTexts(name, Path.GetFileName(other.InstallLocation)), 5, -2, -2);
        }

        /// <summary>
        /// "C:\Apps\Studio" is named by "C:\Apps\Studio\uninstall.exe" but not by "C:\Apps\Studio Two\uninstall.exe".
        /// </summary>
        private static bool NamesFolder(string? text, string folder)
        {
            if (string.IsNullOrEmpty(text))
                return false;

            var start = text.IndexOf(folder, StringComparison.OrdinalIgnoreCase);

            while (start >= 0)
            {
                var end = start + folder.Length;

                if (end == text.Length || text[end] is '\\' or '/' or '"')
                    return true;

                start = text.IndexOf(folder, start + 1, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        private static bool ContainsText(string text, string part)
        {
            return text.Contains(part, StringComparison.OrdinalIgnoreCase);
        }

        private static bool? CompareMachines(MachineType known, MachineType other)
        {
            if (known == MachineType.Unknown || other == MachineType.Unknown)
                return null;

            return known == other;
        }

        /// <summary>
        /// Null when the dates say nothing: more than about a day and a half apart, or one of them has no time of day.
        /// </summary>
        private static bool? CompareDates(DateTime known, DateTime other)
        {
            if (known == default || other == default)
                return null;

            var hours = Math.Abs((known - other).TotalHours);

            if (hours <= 1)
                return true;

            if (hours > 40 || known.TimeOfDay.TotalSeconds < 1 || other.TimeOfDay.TotalSeconds < 1)
                return null;

            return false;
        }

        private static bool? CompareVersions(string? known, string? other)
        {
            if (known is not { Length: >= 4 } || other is not { Length: >= 4 })
                return null;

            return known.StartsWith(other, StringComparison.Ordinal) || other.StartsWith(known, StringComparison.Ordinal) || AreSimilar(known, other);
        }

        private static bool? CompareTexts(string? known, string? other)
        {
            if (known is not { Length: >= 5 } || other is not { Length: >= 5 })
                return null;

            return AreSimilar(known, other);
        }

        private static bool AreSimilar(string known, string other)
        {
            var changes = TextDistance.Measure(known, other, 3);

            return changes == 0 || changes < known.Length / 6;
        }

        private static int Rate(bool? isMatch, int match, int mismatch, int unknown)
        {
            if (isMatch is null)
                return unknown;

            if (isMatch.Value)
                return match;

            return mismatch;
        }
    }
}
