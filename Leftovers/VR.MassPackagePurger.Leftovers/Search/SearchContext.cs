/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Paths;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// One search: made for it and thrown away with it.
    /// </summary>
    internal sealed class SearchContext
    {
        private readonly List<KeyValuePair<LeftoverApp, string>> installLocations;

        public SearchContext(IReadOnlyList<LeftoverApp> installed, SearchFolders folders)
        {
            this.Installed = installed;
            this.Folders = folders;
            this.FolderNames = new(installed, folders);
            this.Owners = new(installed, this.FolderNames);
            this.installLocations = [];

            foreach (var app in installed)
            {
                if (FolderPath.Normalize(app.InstallLocation) is { } location)
                    this.installLocations.Add(new(app, location));
            }
        }

        public IReadOnlyList<LeftoverApp> Installed { get; }

        public SearchFolders Folders { get; }

        public InstallFolderNames FolderNames { get; }

        public AppOwners Owners { get; }

        public IEnumerable<LeftoverApp> GetOthers(LeftoverApp app)
        {
            return this.Installed.Where(other => !ReferenceEquals(other, app));
        }

        /// <summary>
        /// An installed app that says the folder or key is its own, or something in it.
        /// </summary>
        public LeftoverApp? FindOtherWithPlace(LeftoverApp app, string path)
        {
            return this.Installed.FirstOrDefault(other => !AppOwners.IsSame(app, other) && HasPlaceIn(other, path));
        }

        /// <summary>
        /// The same for a folder of no known app.
        /// </summary>
        public LeftoverApp? FindWithPlace(string path)
        {
            return this.Installed.FirstOrDefault(app => HasPlaceIn(app, path));
        }

        private static bool HasPlaceIn(LeftoverApp app, string path)
        {
            return app.Places.Any(place => place.Path.Equals(path, StringComparison.OrdinalIgnoreCase) || place.Path.StartsWith(path + '\\', StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Another app is installed in the folder (normalized) or below it.
        /// </summary>
        public bool IsFolderUsed(string? folder, LeftoverApp? except)
        {
            return this.installLocations.Any(location => !ReferenceEquals(location.Key, except) && FolderPath.IsInside(folder, location.Value));
        }

        /// <summary>
        /// The path (normalized) is another app's folder or inside of it.
        /// </summary>
        public bool IsPathOfOther(string? path, LeftoverApp app)
        {
            return this.installLocations.Any(location => !ReferenceEquals(location.Key, app) && FolderPath.IsInside(location.Value, path));
        }
    }
}