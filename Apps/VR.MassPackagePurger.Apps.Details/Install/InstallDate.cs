/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Install
{
    /// <summary>
    /// When the app's uninstaller appeared, or its folder.
    /// </summary>
    internal sealed class InstallDate : IAppDetail
    {
        private readonly HelperPrograms helpers;

        public InstallDate(HelperPrograms helpers)
        {
            this.helpers = helpers;
        }

        public bool IsNeeded(AppEntry app)
        {
            return app.InstallDate == default && !(string.IsNullOrEmpty(app.UninstallerFullFilename) && string.IsNullOrEmpty(app.InstallLocation));
        }

        public void Add(AppEntry app)
        {
            if (File.Exists(app.UninstallerFullFilename) && !this.IsShared(app))
                app.InstallDate = File.GetCreationTime(app.UninstallerFullFilename);
            else if (Directory.Exists(app.InstallLocation))
                app.InstallDate = Directory.GetCreationTime(app.InstallLocation);
        }

        /// <summary>
        /// Our helpers and steam.exe remove many apps: their dates say nothing about this one.
        /// </summary>
        private bool IsShared(AppEntry app)
        {
            return app.UninstallerKind == UninstallerType.Steam || this.helpers.All.Contains(app.UninstallerFullFilename, StringComparer.OrdinalIgnoreCase);
        }
    }
}
