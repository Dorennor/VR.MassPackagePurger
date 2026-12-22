/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Commands
{
    /// <summary>
    /// Steam always asks before it removes a game; our helper can do it without.
    /// </summary>
    internal sealed class SteamCommands : IAppDetail
    {
        private readonly AppScanOptions options;
        private readonly HelperPrograms helpers;

        public SteamCommands(AppScanOptions options, HelperPrograms helpers)
        {
            this.options = options;
            this.helpers = helpers;
        }

        public bool IsNeeded(AppEntry app)
        {
            return app.UninstallerKind == UninstallerType.Steam && !string.IsNullOrEmpty(app.RatingId);
        }

        public void Add(AppEntry app)
        {
            // "Steam App 440"
            if (!int.TryParse(app.RatingId!.Split(' ')[^1], out var id))
                return;

            if (this.options.ClickThrough || !app.UninstallPossible)
                app.UninstallString = $"\"{this.helpers.Steam}\" uninstall {id}";

            if (this.options.ClickThrough)
                app.QuietUninstallString = $"\"{this.helpers.Steam}\" uninstall /silent {id}";
        }
    }
}
