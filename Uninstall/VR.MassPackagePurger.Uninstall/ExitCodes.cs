/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.ComponentModel;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Properties;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// What the exit code of an uninstaller means.
    /// </summary>
    internal static class ExitCodes
    {
        private const int FileNotFound = 2;
        private const int PathNotFound = 3;
        private const int AccessDenied = 5;
        private const int NotSupported = 50;
        private const int MsiCancelled = 1602;
        private const int NsisRemoved = 1627;
        private const int MsiRestartStarted = 1641;
        private const int MsiRestartNeeded = 3010;
        private const int UnknownCommand = 9009;

        /// <summary>
        /// Ctrl+C or a closed console window.
        /// </summary>
        private const int ConsoleClosed = unchecked((int)0xC000013A);

        /// <summary>
        /// A Store app that is part of Windows.
        /// </summary>
        private const int PartOfWindows = unchecked((int)0x80070032);

        public static ExitCodeResult Read(UninstallerType kind, int exitCode, bool isQuiet)
        {
            if (exitCode == 0)
                return ExitCodeResult.Removed;

            if (exitCode == ConsoleClosed)
                return ExitCodeResult.Cancelled;

            switch (kind)
            {
                case UninstallerType.Msiexec when exitCode is MsiRestartNeeded or MsiRestartStarted:
                case UninstallerType.Nsis when exitCode == NsisRemoved:
                    return ExitCodeResult.Removed;

                // NSIS: 1 is the cancel button, 2 is the script, often also after a cancel.
                case UninstallerType.Msiexec when exitCode == MsiCancelled:
                case UninstallerType.Nsis when exitCode is 1 or 2:
                case UninstallerType.SimpleDelete when exitCode == 1:

                // Inno Setup: 1 is No in its question, but also an error. In its own window it told the user about that itself.
                case UninstallerType.InnoSetup when exitCode == 1 && !isQuiet:
                    return ExitCodeResult.Cancelled;
            }

            if (exitCode is FileNotFound or PathNotFound or AccessDenied or UnknownCommand or PartOfWindows)
                return ExitCodeResult.BadCommand;

            return ExitCodeResult.Failed;
        }

        public static string Describe(int exitCode)
        {
            var text = Localisation.UninstallError_UninstallerReturnedCode + exitCode;

            switch (exitCode)
            {
                case FileNotFound:
                case PathNotFound:
                case AccessDenied:
                    return $"{text} ({new Win32Exception(exitCode).Message})";

                case PartOfWindows:
                    return $"{text} ({new Win32Exception(NotSupported).Message})";

                default:
                    return text;
            }
        }
    }
}