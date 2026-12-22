/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's StoreAppHelper App, nullable-annotated.
*/

namespace VR.MassPackagePurger.Helpers.StoreApps
{
    /// <summary>
    /// A Store app as StoreAppHelper.exe prints it. The names and their order are part of that output.
    /// </summary>
    public sealed class StoreApp
    {
        /// <summary>
        /// A Store app.
        /// </summary>
        public StoreApp(string fullName, string displayName, string publisherDisplayName, string? logo, string installedLocation, bool isProtected)
        {
            this.FullName = fullName;
            this.DisplayName = displayName;
            this.PublisherDisplayName = publisherDisplayName;
            this.Logo = logo;
            this.InstalledLocation = installedLocation;
            this.IsProtected = isProtected;
        }

        /// <summary>
        /// Package full name: what /uninstall takes.
        /// </summary>
        public string FullName { get; }

        /// <summary>
        /// Display name, resolved from the package resources when needed.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Publisher name; empty when none is known.
        /// </summary>
        public string PublisherDisplayName { get; }

        /// <summary>
        /// The logo file, if one was found.
        /// </summary>
        public string? Logo { get; }

        /// <summary>
        /// The package's installed folder.
        /// </summary>
        public string InstalledLocation { get; }

        /// <summary>
        /// Signed by Windows itself (a system app).
        /// </summary>
        public bool IsProtected { get; }
    }
}
