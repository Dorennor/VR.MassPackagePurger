/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Apps.Details.Programs
{
    internal sealed class BrowserMark : IAppDetail
    {
        // One scan is quick, and the next one asks again
        private readonly Lazy<IReadOnlyList<string>> browsers = new(() => WebBrowsers.GetInstalled());

        public bool IsNeeded(AppEntry app)
        {
            return app.SortedExecutables is { Length: > 0 };
        }

        public void Add(AppEntry app)
        {
            app.IsWebBrowser = app.SortedExecutables!.Any(file => this.browsers.Value.Contains(file, StringComparer.OrdinalIgnoreCase));
        }
    }
}
