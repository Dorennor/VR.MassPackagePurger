/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Win32;

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Common.Files
{
    public static class WebBrowsers
    {
        private static readonly string[] BuiltIn =
        [
            Path.Combine(WindowsFolders.ProgramFilesX86, @"Internet Explorer\iexplore.exe"),
            Path.Combine(WindowsFolders.ProgramFiles, @"Internet Explorer\iexplore.exe"),
            Path.Combine(WindowsFolders.WindowsDirectory, @"SystemApps\Microsoft.MicrosoftEdge_8wekyb3d8bbwe\MicrosoftEdgeCP.exe"),
            Path.Combine(WindowsFolders.WindowsDirectory, @"SystemApps\Microsoft.MicrosoftEdge_8wekyb3d8bbwe\MicrosoftEdge.exe"),
        ];

        private static readonly string[] RegisteredKeys = [@"SOFTWARE\Clients\StartMenuInternet", @"SOFTWARE\WOW6432Node\Clients\StartMenuInternet"];

        /// <summary>
        /// The program files of the browsers that are installed for all users.
        /// </summary>
        public static IReadOnlyList<string> GetInstalled()
        {
            return [.. BuiltIn.Where(File.Exists).Concat(RegisteredKeys.SelectMany(ReadRegistered)).Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private static List<string> ReadRegistered(string path)
        {
            var browsers = new List<string>();
            using var key = Registry.LocalMachine.OpenSubKey(path);

            foreach (var name in key?.GetSubKeyNames() ?? [])
            {
                try
                {
                    using var command = key!.OpenSubKey(name + @"\shell\open\command");

                    if (command?.GetText(null) is { Length: > 0 } program)
                        browsers.Add(program.Trim('"'));
                }
                catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException)
                {
                    // Not for us to read: one browser less.
                }
            }

            return browsers;
        }
    }
}
