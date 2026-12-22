/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Apps.Details.Install
{
    /// <summary>
    /// Inno Setup and NSIS put their uninstaller into the app's folder.
    /// </summary>
    internal sealed class UninstallerFolder : IAppDetail
    {
        public bool IsNeeded(AppEntry app)
        {
            return string.IsNullOrEmpty(app.InstallLocation)
                && !string.IsNullOrEmpty(app.UninstallerLocation)
                && app.UninstallerKind is (UninstallerType.Nsis or UninstallerType.InnoSetup);
        }

        public void Add(AppEntry app)
        {
            app.InstallLocation = app.UninstallerLocation;
        }
    }
}
