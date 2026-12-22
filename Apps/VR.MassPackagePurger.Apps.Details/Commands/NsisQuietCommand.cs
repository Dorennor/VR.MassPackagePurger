/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    /// <summary>
    /// NSIS uninstallers have no dependable quiet mode: our helper clicks through them.
    /// </summary>
    internal sealed class NsisQuietCommand : IAppDetail
    {
        private readonly AppScanOptions options;
        private readonly HelperPrograms helpers;

        public NsisQuietCommand(AppScanOptions options, HelperPrograms helpers)
        {
            this.options = options;
            this.helpers = helpers;
        }

        public bool IsNeeded(AppEntry app)
        {
            return this.options.ClickThrough
                && app.UninstallerKind == UninstallerType.Nsis
                && string.IsNullOrEmpty(app.QuietUninstallString)
                && !string.IsNullOrEmpty(app.UninstallString);
        }

        public void Add(AppEntry app)
        {
            var endStuck = string.Empty;

            if (this.options.EndStuck)
                endStuck = "/K ";

            app.QuietUninstallString = $"\"{this.helpers.ClickThrough}\" Nsis {endStuck}{app.UninstallString}";
        }
    }
}
