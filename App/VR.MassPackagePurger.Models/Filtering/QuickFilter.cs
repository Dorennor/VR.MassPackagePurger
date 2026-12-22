namespace VR.MassPackagePurger.Models.Filtering
{
    /// <summary>
    /// Presets of the Quick filters menu (BCU): each sets the filter pane switches at once.
    /// </summary>
    public enum QuickFilter
    {
        Default,
        BasicOnly,
        SystemOnly,
        Everything,
        Autostart,
        WebBrowsers,
        Tweaks,
        Unregistered,
        Updates,
        Invalid,
        WindowsFeatures,
        StoreApps,
    }
}