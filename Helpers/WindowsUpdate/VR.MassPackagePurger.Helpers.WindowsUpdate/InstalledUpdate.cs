/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the values BCU's WinUpdateHelper read from each
    WUA update (UpdateManager.WriteUpdateList) as a record.
*/

namespace VR.MassPackagePurger.Helpers.WindowsUpdate
{
    /// <summary>
    /// An installed Windows update as the Windows Update Agent reports it.
    /// </summary>
    /// <param name="UpdateId">The update's GUID (identity).</param>
    /// <param name="RevisionNumber">Its revision.</param>
    /// <param name="Title">Display title (in the system language).</param>
    /// <param name="IsUninstallable">Whether Windows allows removing it.</param>
    /// <param name="SupportUrl">Support page, if any.</param>
    /// <param name="MinDownloadSize">Smallest download size in bytes.</param>
    /// <param name="MaxDownloadSize">Largest download size in bytes.</param>
    /// <param name="LastDeploymentChangeTime">When it was last deployed.</param>
    public sealed record InstalledUpdate(
        string UpdateId,
        int RevisionNumber,
        string Title,
        bool IsUninstallable,
        string? SupportUrl,
        decimal MinDownloadSize,
        decimal MaxDownloadSize,
        DateTime LastDeploymentChangeTime);
}