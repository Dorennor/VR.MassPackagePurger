/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry.Com
{
    /// <summary>
    /// COM classes whose file is in the app's folder, with everything that refers to them.
    /// </summary>
    internal sealed class ComFinder : ILeftoverFinder
    {
        private readonly IReadOnlyList<string> roots;

        public ComFinder(IReadOnlyList<string> roots)
        {
            this.roots = roots;
        }

        public static IReadOnlyList<string> DefaultRoots =>
        [
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Classes\WOW6432Node",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes",
            @"HKEY_CURRENT_USER\SOFTWARE\Classes\WOW6432Node",
        ];

        public LeftoverCategory Category => LeftoverCategory.Com;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var catalog = new ComCatalog(this.roots);
            var extensions = new Lazy<ExtensionCatalog>(() => new(this.roots));

            return app =>
            {
                if (FolderPath.Normalize(app.InstallLocation) is not { } location || SystemFolders.IsSystemPath(location))
                    return [];

                return catalog.Classes
                    .Where(found => found.Files.Any(file => FolderPath.IsInside(location, file)))
                    .SelectMany(found =>
                    {
                        var isShared = found.Files.Any(file => !FolderPath.IsInside(location, file) || context.IsPathOfOther(file, app));

                        return this.Find(app, found, extensions.Value).Select(leftover => Rate(leftover, isShared));
                    });
            };
        }

        private IEnumerable<Leftover> Find(LeftoverApp app, ComClass found, ExtensionCatalog extensions)
        {
            string[] names = [$"CLSID\\{found.Id}", $"TypeLib\\{found.Id}", .. found.ProgIds];
            var keys = found.InterfaceKeys
                .Concat(this.roots.SelectMany(root => names.Select(name => $"{root}\\{name}")).Where(RegistryPath.Exists))
                .Concat(extensions.GetKeysOfClass(found.Id));

            foreach (var key in keys)
                yield return new RegistryKeyLeftover(key, app, this.Category);

            foreach (var progId in found.ProgIds)
            {
                foreach (var key in extensions.GetOpenWithKeys(progId))
                    yield return new RegistryValueLeftover(key, progId, app, this.Category);
            }
        }

        /// <param name="isShared">A file outside of the app's folder, or of another app, serves the class too.</param>
        private static Leftover Rate(Leftover leftover, bool isShared)
        {
            leftover.Score.Add(Scores.PointsToApp);

            if (isShared)
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }
    }
}
