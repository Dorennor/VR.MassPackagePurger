/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    internal sealed class InnoSetupQuietCommand : IAppDetail
    {
        private readonly AppScanOptions options;

        public InnoSetupQuietCommand(AppScanOptions options)
        {
            this.options = options;
        }

        /// <summary>
        /// Also replaces a registered command: "/SILENT" still shows a window, and without "/NORESTART" the PC may restart unasked.
        /// </summary>
        public bool IsNeeded(AppEntry app)
        {
            return this.options.ClickThrough && app.UninstallerKind == UninstallerType.InnoSetup && !string.IsNullOrEmpty(app.UninstallerFullFilename);
        }

        public void Add(AppEntry app)
        {
            app.QuietUninstallString = $"\"{app.UninstallerFullFilename}\" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
        }
    }
}
