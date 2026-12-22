namespace VR.MassPackagePurger.Models.Filtering
{
    /// <summary>
    /// A quick filter that narrows the list to one kind of app (BCU Quick filters menu).
    /// </summary>
    public enum ShowOnlyFilter
    {
        None,
        SystemComponents,
        Autostart,
        WebBrowsers,
        Tweaks,
        Updates,
        Invalid,
    }
}