/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): new file; the result of RemovePackageAsync BCU's
    StoreAppHelper printed, as a record.
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// The result of removing a package.
    /// </summary>
    /// <param name="Status">How it ended.</param>
    /// <param name="StatusName">Windows' name of the status (for the message of an unexpected one).</param>
    /// <param name="ErrorCode">The operation's error, as text (empty when none).</param>
    /// <param name="ErrorText">The deployment error text (empty when none).</param>
    public sealed record PackageRemoval(PackageRemovalStatus Status, string StatusName, string ErrorCode, string ErrorText);
}