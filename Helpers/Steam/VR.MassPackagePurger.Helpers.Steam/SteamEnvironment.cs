/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's SteamHelper registry lookup and process calls
    (SteamInstallation.FindSteamInstallationLocation, SteamUninstaller) moved here behind ISteamEnvironment.
*/

using System.Diagnostics;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Helpers.Steam
{
    /// <summary>
    /// The real Steam environment: registry, Steam processes, the shell.
    /// </summary>
    public sealed class SteamEnvironment : ISteamEnvironment
    {
        private static readonly string[] InstallPathKeys = [@"SOFTWARE\Valve\Steam", @"SOFTWARE\WOW6432Node\Valve\Steam"];

        /// <inheritdoc />
        public string? FindInstallationDirectory()
        {
            foreach (var keyPath in InstallPathKeys)
            {
                using var key = Registry.LocalMachine.OpenSubKey(keyPath);
                var path = key?.GetValue("InstallPath") as string;

                if (path is not null && Directory.Exists(path))
                    return path;
            }

            using var commandKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Classes\steam\Shell\Open\Command");
            var command = commandKey?.GetValue(null) as string;

            if (command is null)
                return null;

            string? directory;

            try
            {
                directory = Path.GetDirectoryName(SteamCommandSplitter.Split(command).FileName);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }

            if (directory is not null && Directory.Exists(directory))
                return directory;

            return null;
        }

        /// <inheritdoc />
        public bool CloseSteam()
        {
            var processes = Process.GetProcessesByName("Steam");

            foreach (var process in processes)
            {
                process.Kill();
                process.Dispose();
            }

            return processes.Length > 0;
        }

        /// <inheritdoc />
        public void Start(string fileName, string arguments)
        {
            using var process = Process.Start(new ProcessStartInfo(fileName, arguments) { UseShellExecute = true });
        }
    }
}