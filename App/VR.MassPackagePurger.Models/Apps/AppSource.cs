namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// Where an installed app comes from; drives filters and the uninstall route.
    /// </summary>
    public enum AppSource
    {
        Unknown,
        Registry,
        Msi,
        Steam,
        Store,
        Chocolatey,
        Scoop,
        Oculus,
        WindowsFeature,
        WindowsUpdate,
        Script,
        Orphan,
    }
}