/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the data part of BCU's SteamHelper
    SteamApplicationInfo; reading moved to SteamApps.
*/

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// One installed Steam app. SteamHelper.exe prints these properties by name, in this order: keep both.
    /// </summary>
    public sealed class SteamAppInfo
    {
        /// <summary>
        /// Info for the app <paramref name="appId"/>.
        /// </summary>
        public SteamAppInfo(int appId)
        {
            this.AppId = appId;
        }

        /// <summary>
        /// Steam's app id.
        /// </summary>
        public int AppId { get; }

        /// <summary>
        /// Name from the manifest, else the install folder name.
        /// </summary>
        public string? Name { get; init; }

        /// <summary>
        /// Size in bytes as the manifest says it (text).
        /// </summary>
        public string? SizeOnDisk { get; init; }

        /// <summary>
        /// Steam's own uninstall command: "Steam.exe" steam://uninstall/&lt;id&gt;.
        /// </summary>
        public string? UninstallString { get; init; }

        /// <summary>
        /// appmanifest_&lt;id&gt;.acf.
        /// </summary>
        public string? ManifestPath { get; init; }

        /// <summary>
        /// steamapps\common\&lt;installdir&gt;, when it exists.
        /// </summary>
        public string? InstallDirectory { get; init; }

        /// <summary>
        /// steamapps\downloading\&lt;id&gt;, when it exists.
        /// </summary>
        public string? DownloadDirectory { get; init; }

        /// <summary>
        /// steamapps\workshop\appworkshop_&lt;id&gt;.acf, when it exists.
        /// </summary>
        public string? WorkshopManifestPath { get; init; }

        /// <summary>
        /// steamapps\workshop\content\&lt;id&gt;, when it exists.
        /// </summary>
        public string? WorkshopDirectory { get; init; }
    }
}
