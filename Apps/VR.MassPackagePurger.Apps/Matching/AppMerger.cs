/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Reflection;

namespace VR.MassPackagePurger.Apps.Matching
{
    /// <summary>
    /// Joins the lists of two sources: what both know becomes one entry with the details of both.
    /// </summary>
    public static class AppMerger
    {
        private static readonly AppEntry Empty = new();

        private static readonly PropertyInfo[] Properties =
        [
            .. typeof(AppEntry)
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(property => property.CanRead && property.CanWrite && property.PropertyType != typeof(bool))
                .Where(property => property.Name != nameof(AppEntry.UninstallerKind)),
        ];

        // How to uninstall moves as a whole: a command of one source with the kind of the other would run wrongly
        private static readonly PropertyInfo[] UninstallProperties = [.. Properties.Where(IsAboutUninstalling)];

        private static readonly PropertyInfo[] OtherProperties = [.. Properties.Except(UninstallProperties)];

        /// <summary>
        /// Adds <paramref name="found"/> to <paramref name="known"/>. Entries of the same source are never joined.
        /// </summary>
        public static void Merge(List<AppEntry> known, IReadOnlyList<AppEntry> found)
        {
            var added = new List<AppEntry>();

            foreach (var app in found)
            {
                if (FindMatch(known, app) is not { } match)
                {
                    added.Add(app);

                    continue;
                }

                // Its own uninstaller stays, so the kind has to stay as well
                if (match.UninstallPossible)
                    app.UninstallerKind = UninstallerType.Unknown;

                Complete(match, app);
            }

            known.AddRange(added);
        }

        /// <summary>
        /// The surest match, the first one of equals.
        /// </summary>
        private static AppEntry? FindMatch(List<AppEntry> known, AppEntry app)
        {
            var scores = new int[known.Count];
            Parallel.For(0, known.Count, i => scores[i] = AppMatcher.GetScore(known[i], app));
            var best = scores.DefaultIfEmpty().Max();

            if (best <= 0)
                return null;

            return known[Array.IndexOf(scores, best)];
        }

        private static void Complete(AppEntry app, AppEntry other)
        {
            var startupEntries = app.StartupEntries;

            // Steam moves a game to another drive without telling Windows
            if (Directory.Exists(other.InstallLocation) && !Directory.Exists(app.InstallLocation))
                app.InstallLocation = other.InstallLocation;
            else if (Directory.Exists(app.InstallLocation) && !Directory.Exists(other.InstallLocation))
                other.InstallLocation = app.InstallLocation;

            foreach (var property in OtherProperties)
            {
                var value = property.GetValue(other);
                var current = property.GetValue(app);

                if (!IsEmpty(property, value) && (IsEmpty(property, current) || (value is string text && text.Length > ((string)current!).Length)))
                    property.SetValue(app, value);
            }

            if (startupEntries is not null && other.StartupEntries is not null)
                app.StartupEntries = [.. startupEntries, .. other.StartupEntries];

            if (IsBetterUninstaller(app, other))
            {
                app.UninstallerKind = other.UninstallerKind;

                foreach (var property in UninstallProperties)
                {
                    var value = property.GetValue(other);

                    if (!IsEmpty(property, value))
                        property.SetValue(app, value);
                }
            }

            app.ExtraLeftoverFolders.AddRange(other.ExtraLeftoverFolders);
            app.CleanupCommands.AddRange(other.CleanupCommands);
        }

        private static bool IsBetterUninstaller(AppEntry app, AppEntry other)
        {
            if (!app.UninstallPossible || other.UninstallerKind == UninstallerType.PowerShell)
                return true;

            if (app.UninstallerKind == UninstallerType.Unknown)
                return other.UninstallerKind != UninstallerType.Unknown;

            return app.UninstallerKind == UninstallerType.SimpleDelete && other.UninstallPossible;
        }

        private static bool IsAboutUninstalling(PropertyInfo property)
        {
            return property.Name.Contains("uninstall", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsEmpty(PropertyInfo property, object? value)
        {
            return Equals(value, property.GetValue(Empty));
        }
    }
}