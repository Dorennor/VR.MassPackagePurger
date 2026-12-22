/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Icons
{
    internal sealed class ProgramIcon : IAppDetail
    {
        private const int ProgramsToTry = 2;

        public bool IsNeeded(AppEntry app)
        {
            return app.IconBitmap is null
                && app.UninstallerKind != UninstallerType.SdbInst
                && (app.SortedExecutables is not null || !string.IsNullOrEmpty(app.UninstallerFullFilename));
        }

        public void Add(AppEntry app)
        {
            AppIcon.Use(app, [.. (app.SortedExecutables ?? []).Take(ProgramsToTry), app.UninstallerFullFilename]);
        }
    }
}
