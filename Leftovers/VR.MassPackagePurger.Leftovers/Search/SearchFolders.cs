/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// The folders apps are installed to and keep their data in.
    /// </summary>
    /// <param name="ProgramFiles">Those of Windows and the ones the user added.</param>
    /// <param name="Data">Start menu, AppData, ProgramData and VirtualStore.</param>
    /// <param name="UserPrograms">"Programs" folders for installs without administrator rights.</param>
    internal sealed record SearchFolders(IReadOnlyList<string> ProgramFiles, IReadOnlyList<string> Data, IReadOnlyList<string> UserPrograms)
    {
        public static SearchFolders OfThisPc(IReadOnlyList<string> addedProgramFiles)
        {
            var local = WindowsFolders.LocalAppData;
            string[] data =
            [
                WindowsFolders.Programs, WindowsFolders.CommonPrograms, WindowsFolders.AppData, WindowsFolders.CommonAppData, local,
                Path.Combine(WindowsFolders.UserProfile, "AppData", "LocalLow"),
                .. GetSubfolders(Path.Combine(local, "VirtualStore")),
            ];

            return new(
                Distinct([WindowsFolders.ProgramFiles, WindowsFolders.ProgramFilesX86, .. addedProgramFiles]),
                Distinct(data),
                Distinct(new[] { WindowsFolders.AppData, local, WindowsFolders.CommonAppData }.Select(folder => Path.Combine(folder, "Programs"))));
        }

        private static IReadOnlyList<string> Distinct(IEnumerable<string> folders)
        {
            return [.. folders.Select(FolderPath.Normalize).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private static string[] GetSubfolders(string folder)
        {
            if (!Directory.Exists(folder))
                return [];

            return Directory.GetDirectories(folder);
        }
    }
}
