/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    internal sealed class MsiUninstallCommands : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return app.UninstallerKind == UninstallerType.Msiexec
                && app.BundleProviderKey != Guid.Empty
                && (string.IsNullOrEmpty(app.UninstallString) || string.IsNullOrEmpty(app.QuietUninstallString));
        }

        public void Add(AppEntry app)
        {
            if (string.IsNullOrEmpty(app.UninstallString))
                app.UninstallString = MsiCommands.GetUninstall(app.BundleProviderKey);

            if (string.IsNullOrEmpty(app.QuietUninstallString))
                app.QuietUninstallString = MsiCommands.GetQuietUninstall(app.BundleProviderKey);
        }
    }
}
