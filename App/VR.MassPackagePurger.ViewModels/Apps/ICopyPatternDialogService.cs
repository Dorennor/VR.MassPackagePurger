using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    public interface ICopyPatternDialogService
    {
        /// <summary>
        /// BCU "Copy to clipboard → Advanced" for the apps (modal).
        /// </summary>
        void Show(IReadOnlyList<InstalledApp> apps);
    }
}