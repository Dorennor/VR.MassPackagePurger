namespace VR.MassPackagePurger.ViewModels.Apps
{
    public interface ITargetDialogService
    {
        /// <summary>
        /// Shows the target picker (window crosshair, file / shortcut, folder, drop); empty when cancelled.
        /// </summary>
        IReadOnlyList<string> PickTargets();
    }
}