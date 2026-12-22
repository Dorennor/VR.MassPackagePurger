/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// Reads the command lines setups register for the removal.
    /// </summary>
    public static class UninstallCommand
    {
        /// <summary>
        /// The command runs Windows Installer or names an MSI package.
        /// </summary>
        public static bool IsWindowsInstaller(string? command)
        {
            if (string.IsNullOrEmpty(command))
                return false;

            return command.Contains("msiexec ", StringComparison.OrdinalIgnoreCase)
                || command.Contains("msiexec.exe", StringComparison.OrdinalIgnoreCase)
                || command.EndsWith(".msi", StringComparison.OrdinalIgnoreCase);
        }

        public static string? GetProgram(string? command)
        {
            if (string.IsNullOrEmpty(command))
                return null;

            try
            {
                return ProgramCommand.Parse(command).FileName;
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException)
            {
                return null;
            }
        }

        public static string? GetFolder(string? file)
        {
            if (string.IsNullOrEmpty(file))
                return null;

            try
            {
                return Path.GetDirectoryName(file);
            }
            catch (Exception ex) when (ex is ArgumentException or PathTooLongException)
            {
                return null;
            }
        }
    }
}
