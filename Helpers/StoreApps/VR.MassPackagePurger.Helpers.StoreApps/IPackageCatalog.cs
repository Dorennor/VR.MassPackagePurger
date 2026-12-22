/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the PackageManager calls of BCU's
    StoreAppHelper behind an interface, so tests run on fake packages.
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// Windows' package manager as the helper uses it. The real one is <see cref="PackageCatalog"/>; tests use a fake, so
    /// no real app is ever removed.
    /// </summary>
    public interface IPackageCatalog
    {
        /// <summary>
        /// The current user's main packages that are neither disabled nor unavailable. A package that can't be read is
        /// skipped and passed to <paramref name="onError"/>.
        /// </summary>
        IReadOnlyList<StorePackage> FindPackages(Action<Exception> onError);

        /// <summary>
        /// Removes the package <paramref name="fullName"/> and waits for the end.
        /// </summary>
        PackageRemoval RemovePackage(string fullName);
    }
}