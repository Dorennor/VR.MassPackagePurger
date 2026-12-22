/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// Which uninstallers would get in each other's way when they run at the same time.
    /// </summary>
    internal static class Collisions
    {
        public static bool CanRunBeside(AppEntry app, IReadOnlyList<AppEntry> running, IProcessRunner processes)
        {
            if (running.Any(other => Collide(app, other)))
                return false;

            // One is Windows Installer's service, a second one is an installation.
            return app.UninstallerKind != UninstallerType.Msiexec || processes.GetProcessesByName("msiexec").Count <= 1;
        }

        private static bool Collide(AppEntry one, AppEntry other)
        {
            if (GetGroup(one.UninstallerKind) == GetGroup(other.UninstallerKind))
                return true;

            if (one.PublisherTrimmed.Equals(other.PublisherTrimmed, StringComparison.OrdinalIgnoreCase))
                return true;

            var folder = FolderPath.Normalize(one.InstallLocation);
            var otherFolder = FolderPath.Normalize(other.InstallLocation);

            return FolderPath.IsInside(folder, otherFolder) || FolderPath.IsInside(otherFolder, folder);
        }

        /// <summary>
        /// Everything that may use Windows Installer, or may do anything at all, counts as Windows Installer.
        /// </summary>
        private static UninstallerType GetGroup(UninstallerType kind)
        {
            switch (kind)
            {
                case UninstallerType.InnoSetup:
                case UninstallerType.Nsis:
                case UninstallerType.Steam:
                case UninstallerType.StoreApp:
                case UninstallerType.SimpleDelete:
                    return kind;

                default:
                    return UninstallerType.Msiexec;
            }
        }
    }
}
