using UninstallTools;

using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Services.Helpers
{
    /// <summary>
    /// Readable names of BCU's installer kinds (product names, not translated).
    /// </summary>
    public static class UninstallerKindNames
    {
        public static string Get(UninstallerType kind)
        {
            switch (kind)
            {
                case UninstallerType.Unknown:
                    return string.Empty;

                case UninstallerType.Msiexec:
                    return "MSI";

                case UninstallerType.InnoSetup:
                    return "Inno Setup";

                case UninstallerType.Nsis:
                    return "NSIS";

                case UninstallerType.SdbInst:
                    return "SdbInst";

                case UninstallerType.WindowsFeature:
                    return "Windows feature";

                case UninstallerType.WindowsUpdate:
                    return "Windows update";

                case UninstallerType.StoreApp:
                    return "Store app";

                case UninstallerType.SimpleDelete:
                    return "Folder delete";

                default:
                    return kind.ToString();
            }
        }
    }
}