/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Klocman.Extensions;

namespace VR.MassPackagePurger.Apps.Details
{
    /// <summary>
    /// The programs directly in an app's folder and in its folders for binaries ("bin", "x64").
    /// </summary>
    public sealed class ProgramFolder
    {
        private static readonly string[] BinaryFolderNames = CreateBinaryFolderNames();

        private ProgramFolder(IReadOnlyList<FileInfo> programs, IReadOnlyList<DirectoryInfo> binaryFolders, IReadOnlyList<DirectoryInfo> otherFolders)
        {
            this.Programs = programs;
            this.BinaryFolders = binaryFolders;
            this.OtherFolders = otherFolders;
        }

        public IReadOnlyList<FileInfo> Programs { get; }

        public IReadOnlyList<DirectoryInfo> BinaryFolders { get; }

        /// <summary>
        /// Without folders of languages; folders with very short names only when there is nothing else.
        /// </summary>
        public IReadOnlyList<DirectoryInfo> OtherFolders { get; }

        public static bool IsBinaryFolderName(string name)
        {
            return name.StartsWithAny(BinaryFolderNames, StringComparison.OrdinalIgnoreCase);
        }

        public static ProgramFolder Scan(DirectoryInfo folder)
        {
            var programs = new List<FileInfo>(folder.GetFiles("*.exe"));
            var binaryFolders = new List<DirectoryInfo>();
            var otherFolders = new List<DirectoryInfo>();
            var shortNames = new List<DirectoryInfo>();

            foreach (var child in folder.GetDirectories())
            {
                if (IsBinaryFolderName(child.Name))
                {
                    binaryFolders.Add(child);
                    programs.AddRange(GetPrograms(child));
                }
                else if (child.Name.Length <= 3)
                {
                    shortNames.Add(child);
                }
                else if (!IsLanguage(child.Name))
                {
                    otherFolders.Add(child);
                }
            }

            if (programs.Count == 0 && binaryFolders.Count == 0)
                otherFolders.AddRange(shortNames);

            // Many apps carry this console tool; the real 7-Zip is recognised by its other programs
            programs.RemoveAll(file => file.Name.Equals("7z.exe", StringComparison.OrdinalIgnoreCase));

            return new(programs, binaryFolders, otherFolders);
        }

        private static FileInfo[] GetPrograms(DirectoryInfo folder)
        {
            try
            {
                return folder.GetFiles("*.exe");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        private static bool IsLanguage(string name)
        {
            return name.Length == 5 && name[2] == '-';
        }

        private static string[] CreateBinaryFolderNames()
        {
            string[] machines = ["arm64", "aarch64", "32", "64", "x32", "x64", "x86", "x86-64", "ia32", "ia64", "ia-32", "ia-64"];
            string[] connectors = ["-", "_", " ", "."];
            string[] names = ["bin", "binaries", "program", "client", "app", "application", "win", "win7", "win8", "win81", "win10"];
            string[] endings = [.. machines, .. connectors.SelectMany(connector => machines.Select(machine => connector + machine))];

            // Compared by how the folder's name starts, so "bin" already covers "bin-x64"
            return [.. names, .. endings];
        }
    }
}
