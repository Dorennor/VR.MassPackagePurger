using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// Reads the signing certificate through BCU (uninstaller first, then the app's executables). Slow (chain check),
    /// so it runs in the background after the scan; nothing is cached between scans.
    /// </summary>
    public static class AppCertificates
    {
        public static CertificateInfo? Read(InstalledApp app)
        {
            try
            {
                var certificate = app.Entry.GetCertificate();
                if (certificate is null)
                    return null;

                var signer = certificate.GetNameInfo(X509NameType.SimpleName, false);

                return new(signer, app.Entry.IsCertificateValid(true) == true);
            }
            catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}