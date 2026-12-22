/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.Matching;

namespace VR.MassPackagePurger.Apps.Scanning
{
    /// <summary>
    /// Gives every app the autostart entries that belong to it.
    /// </summary>
    internal static class StartupLinker
    {
        public static void Link(IReadOnlyList<AppEntry> apps, IReadOnlyList<StartupEntry> startupEntries, ProgramFolders programFolders)
        {
            var owners = apps.Select(app => new StartupOwner(app.DisplayNameTrimmed, GetOwnFolder(app, programFolders), app.UninstallerLocation)).ToList();
            var matches = StartupMatcher.Match(owners, startupEntries);

            for (var i = 0; i < apps.Count; i++)
            {
                if (matches[i].Count > 0)
                    apps[i].StartupEntries = matches[i];
            }
        }

        private static string? GetOwnFolder(AppEntry app, ProgramFolders programFolders)
        {
            if (string.IsNullOrWhiteSpace(app.InstallLocation) || programFolders.IsShared(app.InstallLocation))
                return null;

            return app.InstallLocation;
        }
    }
}
