namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// What a double-click on an app in the list does.
    /// </summary>
    public enum DoubleClickAction
    {
        DoNothing,
        ToggleCheck,
        Uninstall,
        OpenInstallFolder,

        /// <summary>
        /// Details as set in <see cref="DetailsView"/> (slide-over, docked pane or the Properties window).
        /// </summary>
        ShowDetails,

        /// <summary>
        /// BCU's default: the Properties window.
        /// </summary>
        OpenProperties,
    }
}