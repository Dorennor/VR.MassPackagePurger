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
            this.installLocations = [];

            foreach (var app in installed)
            {
                if (FolderPath.Normalize(app.InstallLocation) is { } location)
                    this.installLocations.Add(new(app, location));
            }
        }

        public IReadOnlyList<LeftoverApp> Installed { get; }

        public SearchFolders Folders { get; }

        public IEnumerable<LeftoverApp> GetOthers(LeftoverApp app)
        {
            return this.Installed.Where(other => !ReferenceEquals(other, app));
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
