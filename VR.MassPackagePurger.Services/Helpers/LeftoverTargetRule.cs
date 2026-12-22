using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Services.Helpers
{
    /// <summary>
    /// Which uninstalled apps get a leftover search. BCU searched only for tasks that ended as "Completed", so a Steam
    /// uninstall that hung and was cancelled (the game was gone anyway) never got its leftovers found. Here the facts decide:
    /// an app whose registry entry and program files are gone is searched, whatever the task status says.
    /// </summary>
    public static class LeftoverTargetRule
    {
        public static bool ShouldSearch(UninstallState state, bool registryKeyExists, bool installFolderHasFiles)
        {
            switch (state)
            {
                case UninstallState.Completed:
                case UninstallState.Invalid:
                    return true;

                case UninstallState.Protected:
                    return false;

                default:
                    return !registryKeyExists && !installFolderHasFiles;
            }
        }
    }
}