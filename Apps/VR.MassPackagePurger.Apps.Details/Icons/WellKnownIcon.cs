/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Icons
{
    internal sealed class WellKnownIcon : IAppDetail
    {
        private static readonly string[] FileNames = ["DisplayIcon.ico", "Icon.ico", "app.ico", "appicon.ico", "application.ico", "logo.ico"];

        public bool IsNeeded(AppEntry app)
        {
            return app.IconBitmap is null
                && app.UninstallerKind != UninstallerType.SdbInst
                && !(string.IsNullOrEmpty(app.InstallLocation) && string.IsNullOrEmpty(app.UninstallerLocation));
        }

        public void Add(AppEntry app)
        {
            string?[] folders = [app.InstallLocation, app.UninstallerLocation];

            AppIcon.Use(app, folders.Where(Directory.Exists).SelectMany(folder => FileNames.Select(name => Path.Combine(folder!, name))));
        }
    }
}
