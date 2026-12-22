/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Programs
{
    internal sealed class ProgramProperties : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return app.SortedExecutables is { Length: > 0 }
                && (string.IsNullOrEmpty(app.RawDisplayName) || string.IsNullOrEmpty(app.DisplayVersion) || string.IsNullOrEmpty(app.Publisher));
        }

        public void Add(AppEntry app)
        {
            FileDetails.Fill(app, app.SortedExecutables![0], true);
        }
    }
}
