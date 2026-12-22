using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Services.Helpers
{
    public static class AppSourceMapper
    {
        public static AppSource Map(UninstallerType kind, bool isOrphaned, bool isRegistered, string? uninstallString)
        {
            switch (kind)
            {
                case UninstallerType.Steam:
                    return AppSource.Steam;

                case UninstallerType.StoreApp:
                    return AppSource.Store;

                case UninstallerType.Chocolatey:
                    return AppSource.Chocolatey;

                case UninstallerType.Oculus:
                    return AppSource.Oculus;

                case UninstallerType.WindowsFeature:
                    return AppSource.WindowsFeature;

                case UninstallerType.WindowsUpdate:
                    return AppSource.WindowsUpdate;

                case UninstallerType.PowerShell:
                    // BCU uses PowerShell for both Scoop apps and its own uninstall scripts.
                    if (uninstallString?.Contains("scoop", StringComparison.OrdinalIgnoreCase) == true)
                        return AppSource.Scoop;

                    return AppSource.Script;
            }

            if (isOrphaned)
                return AppSource.Orphan;

            if (kind == UninstallerType.Msiexec)
                return AppSource.Msi;

            if (isRegistered)
                return AppSource.Registry;

            return AppSource.Unknown;
        }
    }
}