/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Details.Commands;
using VR.MassPackagePurger.Apps.Details.Icons;
using VR.MassPackagePurger.Apps.Details.Install;
using VR.MassPackagePurger.Apps.Details.Programs;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Apps.Details
{
    /// <summary>
    /// Fills in what the sources did not know. A found detail can lead to the next one (an uninstaller's folder to the
    /// programs in it), so after each the first one now needed is next; each runs at most once per app.
    /// </summary>
    public sealed class AppDetails
    {
        private readonly IReadOnlyList<IAppDetail> reliable;
        private readonly IReadOnlyList<IAppDetail> all;

        public AppDetails(AppScanOptions options, ProgramFolders folders, HelperPrograms helpers)
        {
            // The order counts: the first one that finds a detail wins
            this.reliable =
            [
                new ProgramSearch(),
                new RegisteredIcon(),
                new UninstallerFolder(),
                new MsiProduct(folders),
                new QuietAsNormalCommand(),
                new InnoSetupQuietCommand(options),
                new ProgramMachine(),
                new WellKnownIcon(),
                new MsiUninstallCommands(),
                new NsisQuietCommand(options, helpers),
                new EdgeQuietCommand(),
            ];

            this.all =
            [
                .. this.reliable,
                new ProgramProperties(),
                new InstallSize(),
                new ProgramIcon(helpers),
                new SteamCommands(options, helpers),
                new UninstallerSearch(),
                new UninstallerKind(),
                new BrowserMark(),
                new FolderRemovalCommands(helpers),
                // Last: it depends on which uninstaller was found
                new InstallDate(helpers),
            ];
        }

        /// <summary>
        /// Only what is certain, for entries that are still to be compared with other sources.
        /// </summary>
        public void AddReliable(AppEntry app)
        {
            Add(app, this.reliable);
        }

        /// <summary>
        /// Also guesses, such as an uninstaller by its file name.
        /// </summary>
        public void AddAll(AppEntry app)
        {
            Add(app, this.all);
        }

        private static void Add(AppEntry app, IReadOnlyList<IAppDetail> details)
        {
            var waiting = new List<IAppDetail>(details);

            while (waiting.Find(detail => detail.IsNeeded(app)) is { } next)
            {
                waiting.Remove(next);

                try
                {
                    next.Add(app);
                }
                catch (Exception ex)
                {
                    // Files and registry data of any app: whatever is wrong with them must not end the scan
                    AppLog.For(typeof(AppDetails)).LogWarning(ex, "{Detail} failed for {App}", next.GetType().Name, app.DisplayName);
                }
            }
        }
    }
}