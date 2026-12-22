using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Native.Installer;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// What Inno Setup and Windows Installer wrote down about an app, outside of its own folder.
    /// </summary>
    internal static class InstallerReader
    {
        private static readonly string[] SharedKeys =
        [
            @"\SOFTWARE\Classes", @"\SOFTWARE\Microsoft", @"\SOFTWARE\WOW6432Node\Microsoft", @"\SOFTWARE\WOW6432Node\Classes", @"\SOFTWARE\Policies",
            @"\SOFTWARE\RegisteredApplications", @"\SOFTWARE\Clients", @"\SYSTEM", @"\Environment",
        ];

        public static IEnumerable<AppPlace> Read(LeftoverApp app)
        {
            var own = FolderPath.Normalize(app.InstallLocation);
            var kept = new List<string>();

            // Parents first: what is in a recorded folder is covered by it
            foreach (var path in ReadPaths(app).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path.Length))
            {
                if (!IsOwn(path) || FolderPath.IsInside(own, FolderPath.Normalize(path)) || kept.Any(parent => path.StartsWith(parent + '\\', StringComparison.OrdinalIgnoreCase)))
                    continue;

                kept.Add(path);

                yield return new(path, PlaceSource.Installer);
            }
        }

        private static IEnumerable<string> ReadPaths(LeftoverApp app)
        {
            if (app.UninstallerFile is { } uninstaller && Path.GetFileName(uninstaller).StartsWith("unins", StringComparison.OrdinalIgnoreCase))
                return InnoUninstallLog.Read(Path.ChangeExtension(uninstaller, ".dat"));

            if (app.Installer == InstallerKind.WindowsInstaller && app.ProductCode != Guid.Empty)
                return InstallerComponents.Current.GetFiles(app.ProductCode) ?? [];

            return [];
        }

        /// <summary>
        /// Not a part of Windows, nor something other programs put their entries in as well.
        /// </summary>
        private static bool IsOwn(string path)
        {
            const int fewestKeyParts = 3;

            if (path.StartsWith("HKEY_", StringComparison.OrdinalIgnoreCase))
            {
                var key = path[path.IndexOf('\\')..];

                return path.Split('\\').Length >= fewestKeyParts
                    && !SharedKeys.Any(shared => (key + '\\').StartsWith(shared + '\\', StringComparison.OrdinalIgnoreCase));
            }

            return Path.IsPathFullyQualified(path)
                && !SystemFolders.HoldsKnownFolder(path)
                && !SystemFolders.IsSystemPath(path)
                && !path.Contains(@"\Common Files\", StringComparison.OrdinalIgnoreCase);
        }
    }
}
