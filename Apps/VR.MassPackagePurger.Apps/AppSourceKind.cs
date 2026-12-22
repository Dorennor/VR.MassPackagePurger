namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// Where apps are looked for besides the registry and the drives.
    /// </summary>
    public enum AppSourceKind
    {
        Chocolatey,
        Oculus,
        Scoop,
        Tweaks,
        Steam,
        StoreApps,
        WindowsFeatures,
        WindowsUpdates,
    }
}
