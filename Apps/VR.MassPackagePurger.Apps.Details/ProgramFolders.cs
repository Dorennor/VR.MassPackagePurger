/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Details
{
    /// <summary>
    /// The folders apps are installed into.
    /// </summary>
    public sealed class ProgramFolders
    {
        private static readonly string? ProgramFiles = FolderPath.Normalize(WindowsFolders.ProgramFiles);
        private static readonly string? ProgramFilesX86 = FolderPath.Normalize(WindowsFolders.ProgramFilesX86);

        private readonly HashSet<string> shared;

        /// <param name="added">Program folders the user added.</param>
        public ProgramFolders(IReadOnlyList<string> added)
        {
            string?[] own = [ProgramFilesX86, ProgramFiles, .. added.Select(FolderPath.Normalize)];
            string[] parents = [WindowsFolders.AppData, WindowsFolders.LocalAppData, WindowsFolders.CommonAppData];
            var all = own.Concat(parents.Select(parent => FolderPath.Normalize(Path.Combine(parent, "Programs"))));

            this.shared = own.OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            this.Existing = [.. all.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Where(Directory.Exists)];
        }

        public IReadOnlyList<string> Existing { get; }

        /// <summary>
        /// Program Files itself, or a folder of the user for programs: it belongs to no single app.
        /// </summary>
        public bool IsShared(string folder)
        {
            return FolderPath.Normalize(folder) is { } path && this.shared.Contains(path);
        }

        /// <summary>
        /// Program Files tells for which machine its apps are.
        /// </summary>
        public static MachineType GetMachine(string path)
        {
            var folder = FolderPath.Normalize(path);

            if (FolderPath.IsInside(ProgramFilesX86, folder))
                return MachineType.X86;

            if (FolderPath.IsInside(ProgramFiles, folder))
                return MachineType.X64;

            return MachineType.Unknown;
        }
    }
}
