/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the PackageManager calls of BCU's StoreAppHelper
    AppManager (FindPackagesForUserWithPackageTypes, RemovePackageAsync) as the IPackageCatalog adapter.
*/

using System.Security.Principal;

using Windows.ApplicationModel;
using Windows.Foundation;
using Windows.Management.Deployment;

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// The real package catalog: Windows' PackageManager for the current user.
    /// </summary>
    public sealed class PackageCatalog : IPackageCatalog
    {
        /// <inheritdoc />
        public IReadOnlyList<StorePackage> FindPackages(Action<Exception> onError)
        {
            ArgumentNullException.ThrowIfNull(onError);

            var packageManager = new PackageManager();
            var userSecurityId = WindowsIdentity.GetCurrent().User?.Value;
            var result = new List<StorePackage>();

            foreach (var package in packageManager.FindPackagesForUserWithPackageTypes(userSecurityId, PackageTypes.Main))
            {
                if (package.Status.Disabled || package.Status.NotAvailable)
                    continue;

                try
                {
                    if (IsHiddenWindowsPart(package))
                        continue;

                    result.Add(new StorePackage(
                        package.Id.FullName,
                        package.Id.Name,
                        package.DisplayName,
                        package.PublisherDisplayName,
                        package.InstalledLocation.Path,
                        package.EffectiveLocation.Path,
                        package.InstalledLocation.DisplayName,
                        package.SignatureKind == PackageSignatureKind.System));
                }
                catch (SystemException exception)
                {
                    onError(exception);
                }
            }

            return result;
        }

        /// <summary>
        /// Parts of Windows registered as packages without a manifest (SystemApps\SxS): not apps, and reading their name throws.
        /// </summary>
        private static bool IsHiddenWindowsPart(Package package)
        {
            return package.SignatureKind == PackageSignatureKind.System && !File.Exists(Path.Combine(package.InstalledLocation.Path, "AppxManifest.xml"));
        }

        /// <inheritdoc />
        public PackageRemoval RemovePackage(string fullName)
        {
            var operation = new PackageManager().RemovePackageAsync(fullName);
            using var completed = new ManualResetEvent(false);
            operation.Completed += (info, status) => completed.Set();
            completed.WaitOne();

            var status = operation.Status;

            if (status == AsyncStatus.Completed)
                return new PackageRemoval(PackageRemovalStatus.Completed, status.ToString(), string.Empty, string.Empty);

            if (status == AsyncStatus.Canceled)
                return new PackageRemoval(PackageRemovalStatus.Canceled, status.ToString(), string.Empty, string.Empty);

            if (status == AsyncStatus.Error)
            {
                var errorCode = operation.ErrorCode?.ToString() ?? string.Empty;

                return new PackageRemoval(PackageRemovalStatus.Error, status.ToString(), errorCode, operation.GetResults().ErrorText);
            }

            return new PackageRemoval(PackageRemovalStatus.Other, status.ToString(), string.Empty, string.Empty);
        }
    }
}
