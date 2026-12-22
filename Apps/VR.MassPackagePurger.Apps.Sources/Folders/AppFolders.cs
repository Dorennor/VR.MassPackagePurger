/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Sources.Folders
{
    /// <summary>
    /// Apps that are nothing but a folder: portable ones, and what an uninstaller or Windows no longer knows.
    /// </summary>
    public sealed class AppFolders
    {
        private const int DeepestLevel = 2;

        // More programs in one folder: a collection of tools, not an app
        private const int MostPrograms = 40;

        private static readonly string[] CommonNames =
        [
            "Apps", "App", "Applications", "Programs", "Games", "Game", "Portable", "PortableApplications", "PortablePrograms", "PortableGames",
            "PortableApps", "LiberKey",
        ];

        private readonly AppScanOptions options;
        private readonly ProgramFolders programFolders;
        private readonly IReadOnlySet<string> installedPrograms;

        /// <param name="installedPrograms">Programs of Windows Installer products: a folder with only these is no app of its own.</param>
        public AppFolders(AppScanOptions options, ProgramFolders programFolders, IReadOnlySet<string> installedPrograms)
        {
            this.options = options;
            this.programFolders = programFolders;
            this.installedPrograms = installedPrograms;
        }

        /// <summary>
        /// One list per folder looked through; what is in them may be the same app twice.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<AppEntry>> Search(IReadOnlyCollection<AppEntry> known, CancellationToken cancellationToken)
        {
            var taken = this.GetTaken(known);

            return
            [
                .. this.FindProgramFolders(known)
                    .SelectMany(GetFolders)
                    .DistinctBy(folder => folder.FullName, StringComparer.OrdinalIgnoreCase)
                    .AsParallel()
                    .AsOrdered()
                    .WithCancellation(cancellationToken)
                    .Select(folder => this.Search(folder, taken)),
            ];
        }

        public IReadOnlyList<AppEntry> SearchFolder(string folder, IReadOnlyCollection<AppEntry> known)
        {
            return this.Search(new(folder), this.GetTaken(known));
        }

        private IReadOnlyList<AppEntry> Search(DirectoryInfo folder, IReadOnlyList<string> taken)
        {
            if (!folder.Exists || SystemFolders.IsSystem(folder) || folder.Name.StartsWith("Windows", StringComparison.OrdinalIgnoreCase))
                return [];

            var apps = new List<AppEntry>();
            this.Search(folder, 0, taken, apps);

            return apps;
        }

        private void Search(DirectoryInfo folder, int level, IReadOnlyList<string> taken, List<AppEntry> apps)
        {
            if (level > DeepestLevel || taken.Any(place => FolderPath.IsInside(place, folder.FullName)))
                return;

            ProgramFolder content;

            try
            {
                content = ProgramFolder.Scan(folder);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return;
            }

            if (content.Programs.Count > MostPrograms)
                return;

            if (SystemFolders.IsKnown(folder.FullName) || (content.Programs.Count == 0 && content.BinaryFolders.Count == 0))
            {
                foreach (var child in content.OtherFolders)
                    this.Search(child, level + 1, taken, apps);

                return;
            }

            if (content.Programs.Count > 0 && !content.Programs.All(program => this.installedPrograms.Contains(program.FullName)))
                apps.Add(Create(folder, level, content.Programs));
        }

        private static AppEntry Create(DirectoryInfo folder, int level, IReadOnlyList<FileInfo> programs)
        {
            var own = folder;
            string? publisher = null;

            // Program Files\Publisher\App, but App\bin is still App
            if (level > 0 && folder.Parent is { } parent)
            {
                if (ProgramFolder.IsBinaryFolderName(folder.Name))
                    own = parent;
                else
                    publisher = parent.Name;
            }

            var app = new AppEntry
            {
                RawDisplayName = own.Name,
                Publisher = publisher,
                InstallLocation = own.FullName,
                InstallDate = folder.CreationTime,
                Is64Bit = ProgramFolders.GetMachine(folder.FullName),
                IsOrphaned = true,
            };

            app.SortedExecutables = [.. ProgramRanking.Sort(programs, app.DisplayNameTrimmed).Select(file => file.FullName)];
            FileDetails.Fill(app, app.SortedExecutables[0], false);

            return app;
        }

        /// <summary>
        /// Folders of the known apps. Program Files and what is above it belongs to no app, whatever the app says.
        /// </summary>
        private IReadOnlyList<string> GetTaken(IReadOnlyCollection<AppEntry> known)
        {
            return
            [
                .. known
                    .SelectMany(app => (string?[])[app.InstallLocation, app.UninstallerLocation, GetIconFolder(app.DisplayIcon)])
                    .Select(FolderPath.Normalize)
                    .OfType<string>()
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Where(place => !this.programFolders.Existing.Any(folder => FolderPath.IsInside(place, folder))),
            ];
        }

        private static string? GetIconFolder(string? icon)
        {
            if (string.IsNullOrEmpty(icon))
                return null;

            // "C:\Apps\Studio\app.exe,0"
            if (!File.Exists(icon) && ProgramCommand.TryParse(icon, out var command))
                icon = command.FileName;

            return Path.GetDirectoryName(icon);
        }

        private IEnumerable<DirectoryInfo> FindProgramFolders(IReadOnlyCollection<AppEntry> known)
        {
            var folders = this.programFolders.Existing.Select(folder => new DirectoryInfo(folder));

            if (!this.options.DetectProgramFolders)
                return folders;

            return folders.Concat(FindSharedParents(known)).Concat(this.FindOnDrives());
        }

        /// <summary>
        /// A folder with two or more known apps probably holds others.
        /// </summary>
        private static IEnumerable<DirectoryInfo> FindSharedParents(IReadOnlyCollection<AppEntry> known)
        {
            return known
                .Select(app => Path.GetDirectoryName(FolderPath.Normalize(app.InstallLocation)))
                .OfType<string>()
                .GroupBy(parent => parent, StringComparer.OrdinalIgnoreCase)
                .Where(parent => parent.Count() > 1 && !parent.Key.Contains(@"\Common Files", StringComparison.OrdinalIgnoreCase))
                .Select(parent => new DirectoryInfo(parent.Key));
        }

        private IEnumerable<DirectoryInfo> FindOnDrives()
        {
            return DriveInfo.GetDrives()
                .Where(drive => drive.DriveType == DriveType.Fixed || (this.options.RemovableDrives && drive.DriveType == DriveType.Removable))
                .Where(drive => drive.IsReady)
                .SelectMany(drive => GetFolders(drive.RootDirectory))
                .Where(folder => CommonNames.Contains(folder.Name, StringComparer.OrdinalIgnoreCase));
        }

        private static DirectoryInfo[] GetFolders(DirectoryInfo parent)
        {
            try
            {
                return parent.GetDirectories();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.For(typeof(AppFolders)).LogDebug("{Folder} can't be searched: {Reason}", parent.FullName, ex.Message);

                return [];
            }
        }
    }
}
