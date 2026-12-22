/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Win32;

using VR.MassPackagePurger.Common.RegistryKeys;

namespace VR.MassPackagePurger.Common.Paths
{
    public static class ProgramFinder
    {
        private const string AppPaths = @"Software\Microsoft\Windows\CurrentVersion\App Paths";

        /// <summary>
        /// Where Windows finds a program that is started by its name only; null when it doesn't.
        /// </summary>
        /// <param name="fileName">With its extension.</param>
        public static string? Find(string fileName)
        {
            var folders = Environment.GetEnvironmentVariable("PATH")?.Split(';', StringSplitOptions.RemoveEmptyEntries) ?? [];

            return folders.Select(folder => Path.Combine(folder.Trim('"'), fileName)).FirstOrDefault(File.Exists) ?? FindRegistered(fileName);
        }

        private static string? FindRegistered(string fileName)
        {
            var path = Path.Combine(AppPaths, fileName);
            using var key = Registry.CurrentUser.OpenSubKey(path) ?? Registry.LocalMachine.OpenSubKey(path);

            return key?.GetText(null);
        }
    }
}
