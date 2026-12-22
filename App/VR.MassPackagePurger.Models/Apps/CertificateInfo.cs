namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// Who signed the uninstaller (or the app's main file) and whether Windows trusts that signature.
    /// </summary>
    public record CertificateInfo(string Signer, bool IsValid);
}