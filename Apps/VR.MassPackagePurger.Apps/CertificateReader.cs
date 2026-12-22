/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using VR.MassPackagePurger.Native.Installer;

namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// The certificate an app is signed with: of its main programs, its MSI package or its uninstaller.
    /// </summary>
    internal static class CertificateReader
    {
        private const int MaxPrograms = 2;

        public static X509Certificate2? Read(AppEntry app)
        {
            // The app is gone or broken: marked as such anyway
            if (!app.IsValid)
                return null;

            foreach (var file in (app.SortedExecutables ?? []).Take(MaxPrograms))
            {
                if (TryRead(file) is { } ofProgram)
                    return ofProgram;
            }

            // After the programs: the packages Windows keeps are changed, so their signature doesn't verify
            if (app.UninstallerKind == UninstallerType.Msiexec && InstallerProducts.GetCertificate(app.BundleProviderKey) is { } ofPackage)
                return ofPackage;

            if (string.IsNullOrEmpty(app.UninstallerFullFilename))
                return null;

            return TryRead(app.UninstallerFullFilename);
        }

        private static X509Certificate2? TryRead(string file)
        {
            try
            {
#pragma warning disable SYSLIB0057 // The replacement (X509CertificateLoader) can't read the signature of a program
                return new X509Certificate2(file);
#pragma warning restore SYSLIB0057
            }
            catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException or ArgumentException)
            {
                return null;
            }
        }
    }
}
