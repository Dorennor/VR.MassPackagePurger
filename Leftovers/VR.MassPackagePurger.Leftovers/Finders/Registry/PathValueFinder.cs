/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using Microsoft.Win32;

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Lists Windows keeps as registry values, one per file or folder: finds the values that lie in the app's folder.
    /// </summary>
    internal abstract class PathValueFinder : ILeftoverFinder
    {
        private readonly IReadOnlyList<string> keys;

        protected PathValueFinder(IReadOnlyList<string> keys)
        {
            this.keys = keys;
        }

        public abstract LeftoverCategory Category { get; }

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var values = this.keys.SelectMany(this.ReadValues).ToList();

            return app =>
            {
                if (FolderPath.Normalize(app.InstallLocation) is not { } location)
                    return [];

                return values.Where(value => FolderPath.IsInside(location, value.Path)).Select(value => this.Create(context, app, value));
            };
        }

        /// <summary>
        /// The file or folder a value is about, null when it is about something else.
        /// </summary>
        protected abstract string? GetPath(RegistryKey key, string valueName);

        /// <summary>
        /// The path is readable but the value's name isn't.
        /// </summary>
        protected virtual bool IsNameEncoded => false;

        private IReadOnlyList<PathValue> ReadValues(string keyPath)
        {
            using var key = RegistryPath.TryOpen(keyPath);

            if (key is null)
                return [];

            var values = new List<PathValue>();

            foreach (var name in key.GetValueNames())
            {
                var path = this.GetPath(key, name);

                if (FolderPath.Normalize(path) is { } normalized)
                    values.Add(new(keyPath, name, path!, normalized));
            }

            return values;
        }

        private RegistryValueLeftover Create(SearchContext context, LeftoverApp app, PathValue value)
        {
            string? displayName = null;

            if (this.IsNameEncoded)
                displayName = value.Text;

            var leftover = new RegistryValueLeftover(value.KeyPath, value.Name, app, this.Category) { DisplayName = displayName };
            leftover.Score.Add(Scores.PointsToApp);

            if (context.IsPathOfOther(value.Path, app))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }

        private sealed record PathValue(string KeyPath, string Name, string Text, string Path);
    }
}
