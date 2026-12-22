/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    /// <summary>
    /// Developer builds of Edge ask unless they are told to force it.
    /// </summary>
    internal sealed class EdgeQuietCommand : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return string.IsNullOrEmpty(app.QuietUninstallString)
                && app.UninstallString is { } command
                && command.Contains("--msedge-beta", StringComparison.Ordinal)
                && command.Contains("--uninstall", StringComparison.Ordinal);
        }

        public void Add(AppEntry app)
        {
            app.QuietUninstallString = app.UninstallString!.Replace("--uninstall", "--force-uninstall", StringComparison.Ordinal);
        }
    }
}
