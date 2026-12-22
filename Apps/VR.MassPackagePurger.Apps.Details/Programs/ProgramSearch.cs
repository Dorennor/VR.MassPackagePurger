/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Programs
{
    internal sealed class ProgramSearch : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return app.SortedExecutables is null && !string.IsNullOrEmpty(app.InstallLocation);
        }

        public void Add(AppEntry app)
        {
            var folder = new DirectoryInfo(app.InstallLocation!);

            if (folder.Exists)
                app.SortedExecutables = [.. ProgramRanking.Sort(ProgramFolder.Scan(folder).Programs, app.DisplayNameTrimmed).Select(file => file.FullName)];
        }
    }
}
