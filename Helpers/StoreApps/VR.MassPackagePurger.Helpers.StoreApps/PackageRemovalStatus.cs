/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the AsyncStatus values BCU's StoreAppHelper
    checked after RemovePackageAsync.
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// How a package removal ended.
    /// </summary>
    public enum PackageRemovalStatus
    {
        /// <summary>
        /// Removed.
        /// </summary>
        Completed,

        /// <summary>
        /// Cancelled.
        /// </summary>
        Canceled,

        /// <summary>
        /// Failed; see the error text.
        /// </summary>
        Error,

        /// <summary>
        /// Any other status (should not happen once the operation has finished).
        /// </summary>
        Other,
    }
}