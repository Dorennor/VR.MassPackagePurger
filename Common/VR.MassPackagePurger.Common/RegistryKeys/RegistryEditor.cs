/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.ComponentModel;
using System.Diagnostics;

using Microsoft.Win32;

using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Common.RegistryKeys
{
    public static class RegistryEditor
    {
        /// <summary>
        /// Opens Registry Editor at the key, in a window of its own: one that is open already stays as it is.
        /// </summary>
        /// <exception cref="IOException">It did not start.</exception>
        public static void Show(string path)
        {
            try
            {
                using (var settings = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Applets\Regedit"))
                    settings.SetValue("LastKey", path);

                using var editor = Process.Start(Path.Combine(WindowsFolders.WindowsDirectory, "regedit.exe"), "/m");
            }
            catch (Exception ex) when (ex is Win32Exception or UnauthorizedAccessException)
            {
                throw new IOException("Failed to open Registry Editor.", ex);
            }
        }
    }
}
