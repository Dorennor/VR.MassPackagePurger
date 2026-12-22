/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    internal sealed class FolderRemovalCommands : IAppDetail
    {
        private readonly HelperPrograms helpers;

        public FolderRemovalCommands(HelperPrograms helpers)
        {
            this.helpers = helpers;
        }

        public bool IsNeeded(AppEntry app)
        {
            return app.UninstallerKind == UninstallerType.SimpleDelete
                && !string.IsNullOrEmpty(app.InstallLocation)
                && (string.IsNullOrEmpty(app.UninstallString) || string.IsNullOrEmpty(app.QuietUninstallString));
        }

        public void Add(AppEntry app)
        {
            if (string.IsNullOrEmpty(app.UninstallString))
                app.UninstallString = $"\"{this.helpers.FolderRemoval}\" \"{app.InstallLocation}\\\"";

            if (string.IsNullOrEmpty(app.QuietUninstallString))
                app.QuietUninstallString = $"\"{this.helpers.FolderRemoval}\" /Q \"{app.InstallLocation}\\\"";
        }
    }
}
