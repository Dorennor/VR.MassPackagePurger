/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security.Cryptography.X509Certificates;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.ApplicationInstallationAndServicing;

namespace VR.MassPackagePurger.Native.Installer
{
    /// <summary>
    /// The products Windows Installer (MSI) has installed.
    /// </summary>
    public static class InstallerProducts
    {
        private const int InitialValueLength = 512;

        /// <summary>
        /// Room for "{…}" and the closing zero.
        /// </summary>
        private const int IdBufferLength = 39;

        public static IReadOnlyList<Guid> GetAll()
        {
            var products = new List<Guid>();
            Span<char> buffer = stackalloc char[IdBufferLength];

            for (var index = 0u; PInvoke.MsiEnumProducts(index, buffer) == (uint)WIN32_ERROR.ERROR_SUCCESS; index++)
            {
                if (Guid.TryParse(buffer[..^1], out var product))
                    products.Add(product);
            }

            return products;
        }

        /// <summary>
        /// Installed for the current user or for another one.
        /// </summary>
        public static bool IsInstalled(Guid product)
        {
            var state = PInvoke.MsiQueryProductState(product.ToString("B"));

            return state is INSTALLSTATE.INSTALLSTATE_DEFAULT or INSTALLSTATE.INSTALLSTATE_ABSENT;
        }

        /// <summary>
        /// A value from <see cref="InstallerProperties"/>, or null when the product doesn't have it.
        /// </summary>
        public static string? GetProperty(Guid product, string property)
        {
            var id = product.ToString("B");
            var length = (uint)InitialValueLength;
            var buffer = new char[length];
            var result = PInvoke.MsiGetProductInfo(id, property, buffer, ref length);

            if (result == (uint)WIN32_ERROR.ERROR_MORE_DATA)
            {
                // The returned length leaves out the closing zero.
                length++;
                buffer = new char[length];
                result = PInvoke.MsiGetProductInfo(id, property, buffer, ref length);
            }

            if (result != (uint)WIN32_ERROR.ERROR_SUCCESS)
                return null;

            return new string(buffer, 0, (int)length);
        }

        /// <summary>
        /// Who signed the installer package Windows keeps for the product, or null when it isn't signed.
        /// </summary>
        public static unsafe X509Certificate2? GetCertificate(Guid product)
        {
            var package = GetProperty(product, InstallerProperties.LocalPackage);

            if (package is null || !Path.IsPathRooted(package) || !File.Exists(package))
                return null;

            var result = PInvoke.MsiGetFileSignatureInformation(package, 0, out var context, []);

            if (result.Failed || context is null)
                return null;

            try
            {
                return new X509Certificate2((nint)context);
            }
            finally
            {
                PInvoke.CertFreeCertificateContext(context);
            }
        }
    }
}
