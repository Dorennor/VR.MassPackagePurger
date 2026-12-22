/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the Windows Package values BCU's
    StoreAppHelper read, as a record the PackageManager adapter fills.
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// An installed main package of the current user, as Windows reports it.
    /// </summary>
    /// <param name="FullName">Package full name (name_version_arch_resource_publisherId).</param>
    /// <param name="Name">Package name (identity).</param>
    /// <param name="DisplayName">Windows' display name of the package; may be empty or an ms-resource reference.</param>
    /// <param name="PublisherDisplayName">Windows' publisher name; may be empty.</param>
    /// <param name="InstalledPath">The installed location.</param>
    /// <param name="EffectivePath">The effective location (differs for packages with external content).</param>
    /// <param name="InstalledLocationName">The installed folder's display name (last fallback for the app name).</param>
    /// <param name="IsSystemSigned">Signed by Windows itself (a system app).</param>
    public sealed record StorePackage(
        string FullName,
        string Name,
        string? DisplayName,
        string? PublisherDisplayName,
        string InstalledPath,
        string EffectivePath,
        string InstalledLocationName,
        bool IsSystemSigned);
}