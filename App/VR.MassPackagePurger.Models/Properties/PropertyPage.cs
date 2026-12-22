using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Models.Properties
{
    /// <summary>
    /// Tabs of the Properties window (BCU: Overview, Uninstaller information, Registry, Certificate; autostart entries are shown from <see cref="InstalledApp.Autostart"/>).
    /// </summary>
    public enum PropertyPage
    {
        Overview,
        Uninstaller,
        Registry,
        Certificate,
    }
}