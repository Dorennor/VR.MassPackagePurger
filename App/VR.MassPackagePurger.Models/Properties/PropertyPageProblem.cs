namespace VR.MassPackagePurger.Models.Properties
{
    /// <summary>
    /// Why a Properties tab has nothing to show.
    /// </summary>
    public enum PropertyPageProblem
    {
        None,
        NoUninstaller,
        UninstallerMissing,
        MsiUninstaller,
        NotInRegistry,
        NoCertificate,
        Failed,
    }
}