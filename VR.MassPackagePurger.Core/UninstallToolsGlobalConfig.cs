/*
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): only what uninstalling needs is left; the scan has its own options in VR.MassPackagePurger.Apps.
*/

using System;
using System.IO;

namespace UninstallTools
{
    public static class UninstallToolsGlobalConfig
    {
        /// <summary>
        ///     Folder of this program and its helpers.
        /// </summary>
        internal static string AppLocation { get; } = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

        /// <summary>
        ///     Use the automatizer daemon to automatically get rid of any stuck uninstallers
        /// </summary>
        public static bool UseQuietUninstallDaemon { get; set; }

        public static string UninstallerAutomatizerPath { get; } = HelperPrograms.OfThisApp.ClickThrough;

        public static bool UninstallerAutomatizerExists { get; } = File.Exists(UninstallerAutomatizerPath);
    }
}
