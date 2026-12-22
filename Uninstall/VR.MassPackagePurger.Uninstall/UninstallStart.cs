/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Text.RegularExpressions;

using Klocman.Extensions;
using Klocman.Tools;

using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// The process that uninstalls an app.
    /// </summary>
    internal static partial class UninstallStart
    {
        /// <summary>
        /// The quiet command if asked for and available, else the normal one.
        /// </summary>
        /// <exception cref="NoUninstallerException">The app has neither.</exception>
        public static ProcessStartInfo Create(AppEntry app, bool quiet)
        {
            var isQuiet = quiet && app.QuietUninstallPossible;
            var command = GetNormalCommand(app);

            if (isQuiet)
                command = GetQuietCommand(app);

            if (string.IsNullOrEmpty(command))
                throw new NoUninstallerException();

            ProcessStartInfo start;

            try
            {
                start = ProcessTools.SeparateArgsFromCommand(command).ToProcessStartInfo();
            }
            catch (FormatException)
            {
                // Windows may still make sense of it.
                return new(command) { UseShellExecute = true };
            }

            start.UseShellExecute = true;

            if (isQuiet && IsCommandLineTool(app))
                start.WindowStyle = ProcessWindowStyle.Minimized;

            return start;
        }

        /// <summary>
        /// The quiet uninstaller only has a console window: nothing to click there.
        /// </summary>
        public static bool IsCommandLineTool(AppEntry app)
        {
            if (app.UninstallerKind is UninstallerType.PowerShell or UninstallerType.Steam or UninstallerType.WindowsFeature
                or UninstallerType.WindowsUpdate or UninstallerType.StoreApp or UninstallerType.Oculus)
                return true;

            var command = GetQuietCommand(app) ?? string.Empty;

            return command.StartsWith("cmd ", StringComparison.OrdinalIgnoreCase) || command.Contains("cmd.exe", StringComparison.OrdinalIgnoreCase);
        }

        public static string? GetQuietCommand(AppEntry app)
        {
            if (string.IsNullOrEmpty(app.QuietUninstallString) && app.UninstallerKind == UninstallerType.Msiexec && app.BundleProviderKey != Guid.Empty)
                return MsiCommands.GetQuietUninstall(app.BundleProviderKey);

            return app.QuietUninstallString;
        }

        /// <summary>
        /// MSI products are usually registered with "MsiExec.exe /I{code}": the change / repair dialog. Without a dialog of
        /// its own the package then does nothing and reports success. Windows' own "Uninstall" removes them, so /X is used.
        /// </summary>
        private static string? GetNormalCommand(AppEntry app)
        {
            if (app.UninstallerKind != UninstallerType.Msiexec || string.IsNullOrEmpty(app.UninstallString))
                return app.UninstallString;

            return ChangeCommand().Replace(app.UninstallString, "$1/X$2");
        }

        [GeneratedRegex(@"^(\s*""?[^""]*msiexec(?:\.exe)?""?\s+)/I\s*(\{[0-9A-F-]{36}\}\s*)$", RegexOptions.IgnoreCase)]
        private static partial Regex ChangeCommand();
    }
}
