using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Models.Uninstall
{
    /// <summary>
    /// One app to uninstall and whether to run its quiet uninstaller (only honoured when it has one).
    /// </summary>
    public sealed record UninstallRequest(InstalledApp App, bool Quiet);
}