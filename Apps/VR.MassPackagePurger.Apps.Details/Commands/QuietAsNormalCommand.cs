/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    /// <summary>
    /// An app with only a quiet command is uninstalled with that one.
    /// </summary>
    internal sealed class QuietAsNormalCommand : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return string.IsNullOrEmpty(app.UninstallString) && !string.IsNullOrEmpty(app.QuietUninstallString);
        }

        public void Add(AppEntry app)
        {
            app.UninstallString = app.QuietUninstallString;
        }
    }
}
