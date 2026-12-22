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

        private readonly HelperPrograms helpers;

        public ProgramIcon(HelperPrograms helpers)
        {
            this.helpers = helpers;
        }

        public bool IsNeeded(AppEntry app)
        {
            return app.IconBitmap is null
                && app.UninstallerKind != UninstallerType.SdbInst
                && (app.SortedExecutables is not null || this.HasOwnUninstaller(app));
        }

        public void Add(AppEntry app)
        {
            var files = (app.SortedExecutables ?? []).Take(ProgramsToTry).ToList();

            if (this.HasOwnUninstaller(app))
                files.Add(app.UninstallerFullFilename!);

            AppIcon.Use(app, files);
        }

        /// <summary>
        /// Our helpers have the icon of this program, which says nothing about the app.
        /// </summary>
        private bool HasOwnUninstaller(AppEntry app)
        {
            return !string.IsNullOrEmpty(app.UninstallerFullFilename)
                && !this.helpers.All.Contains(app.UninstallerFullFilename, StringComparer.OrdinalIgnoreCase);
        }
    }
}