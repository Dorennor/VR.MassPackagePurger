namespace VR.MassPackagePurger.ViewModels.Apps
{
    public interface IPropertiesDialogService
    {
        /// <summary>
        /// Shows the Properties window for the apps (modal, like BCU).
        /// </summary>
        void Show(IReadOnlyList<AppItemViewModel> apps);
    }
}