/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Klocman.Tools;

namespace VR.MassPackagePurger.Startup.Matching
{
    /// <summary>
    /// Finds the apps autostart entries belong to: by product name, or by the folder their program is in.
    /// </summary>
    public static class StartupMatcher
    {
        /// <summary>
        /// The entries of each app, in the order of <paramref name="owners"/>.
        /// </summary>
        public static IReadOnlyList<IReadOnlyList<StartupEntry>> Match(IReadOnlyList<StartupOwner> owners, IReadOnlyList<StartupEntry> entries)
        {
            var matches = owners.Select(_ => new List<StartupEntry>()).ToList();

            foreach (var entry in entries)
            {
                var installed = GetDeepest(owners, owner => owner.InstallLocation, entry);
                var uninstallers = GetDeepest(owners, owner => owner.UninstallerLocation, entry);

                for (var i = 0; i < owners.Count; i++)
                {
                    if (installed.Contains(i) || uninstallers.Contains(i) || MatchesName(owners, owners[i], entry))
                        matches[i].Add(entry);
                }
            }

            return matches;
        }

        /// <summary>
        /// The apps whose folder holds the entry's program, only those with the most specific folder.
        /// </summary>
        private static HashSet<int> GetDeepest(IReadOnlyList<StartupOwner> owners, Func<StartupOwner, string?> getLocation, StartupEntry entry)
        {
            var inside = Enumerable.Range(0, owners.Count).Where(i => IsInside(entry, getLocation(owners[i]))).ToList();

            if (inside.Count == 0)
                return [];

            var longest = inside.Max(i => getLocation(owners[i])!.Length);

            return [.. inside.Where(i => getLocation(owners[i])!.Length == longest)];
        }

        private static bool MatchesName(IReadOnlyList<StartupOwner> owners, StartupOwner owner, StartupEntry entry)
        {
            return !string.IsNullOrEmpty(entry.ProductName) && IsSameName(entry.ProductName, owner.Name) && !RunsFromAnotherApp(owners, owner, entry);
        }

        /// <summary>
        /// Programs of a product family can carry the same product name; their folder tells them apart.
        /// </summary>
        private static bool RunsFromAnotherApp(IReadOnlyList<StartupOwner> owners, StartupOwner owner, StartupEntry entry)
        {
            if (string.IsNullOrEmpty(owner.InstallLocation) || IsInside(entry, owner.InstallLocation))
                return false;

            return owners.Any(other => IsInside(entry, other.InstallLocation) && !IsSameName(other.Name, owner.Name));
        }

        private static bool IsSameName(string? first, string? second)
        {
            return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsInside(StartupEntry entry, string? location)
        {
            // The plain comparison first: it is fast and rules out nearly everything
            return !string.IsNullOrEmpty(location)
                && entry.CommandFilePath?.StartsWith(location, StringComparison.OrdinalIgnoreCase) == true
                && PathTools.SubPathIsInsideBasePath(location, entry.CommandFilePath, false, true);
        }
    }
}
