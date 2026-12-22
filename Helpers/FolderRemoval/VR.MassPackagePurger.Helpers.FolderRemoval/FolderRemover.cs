/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's UniversalUninstaller deletion apart from its
    window; it no longer follows junctions and symbolic links, and one locked file does not stop the rest.
*/

using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;

namespace VR.MassPackagePurger.Helpers.FolderRemoval
{
    public sealed class FolderRemover : IFolderRemover
    {
        private const int EmptyFolderTries = 20;

        public FolderEntry Read(string path)
        {
            return Read(new DirectoryInfo(path));
        }

        public IReadOnlyList<RemovalFailure> Delete(IReadOnlyList<string> paths, IProgress<string>? progress = null)
        {
            var failures = new List<RemovalFailure>();

            foreach (var path in paths)
            {
                if (Directory.Exists(path))
                    DeleteItem(new DirectoryInfo(path), progress, failures);
                else if (File.Exists(path))
                    DeleteItem(new FileInfo(path), progress, failures);
            }

            return failures;
        }

        private static FolderEntry Read(FileSystemInfo item)
        {
            var isLink = item.LinkTarget is not null;

            if (item is FileInfo file)
            {
                var size = 0L;

                if (!isLink)
                    size = file.Length;

                return new(file.FullName, false, isLink, size, []);
            }

            IReadOnlyList<FolderEntry> children = [];

            if (!isLink)
                children = ReadChildren((DirectoryInfo)item);

            return new(item.FullName, true, isLink, children.Sum(child => child.Size), children);
        }

        private static FolderEntry[] ReadChildren(DirectoryInfo folder)
        {
            try
            {
                return [.. folder.EnumerateFileSystemInfos()
                    .Select(Read)
                    .OrderByDescending(child => child.IsFolder)
                    .ThenBy(child => child.Name, StringComparer.CurrentCultureIgnoreCase)];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Shown as empty; deleting it reports the reason.
                return [];
            }
        }

        private static bool DeleteItem(FileSystemInfo item, IProgress<string>? progress, List<RemovalFailure> failures)
        {
            progress?.Report(item.FullName);

            try
            {
                // Deleting a link removes only the link: what it points to belongs to someone else.
                if (item is DirectoryInfo folder && item.LinkTarget is null && !DeleteContent(folder, progress, failures))
                    return false;

                item.Attributes &= ~FileAttributes.ReadOnly;

                if (item is DirectoryInfo)
                    DeleteEmptyFolder(item.FullName);
                else
                    item.Delete();

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failures.Add(new(item.FullName, ex.Message));

                return false;
            }
        }

        private static bool DeleteContent(DirectoryInfo folder, IProgress<string>? progress, List<RemovalFailure> failures)
        {
            var isEmpty = true;

            foreach (var child in folder.GetFileSystemInfos())
                isEmpty &= DeleteItem(child, progress, failures);

            return isEmpty;
        }

        /// <summary>
        /// Windows finishes deleting a file only when its last reader lets go, so the folder may stay "not empty" for a
        /// moment.
        /// </summary>
        private static void DeleteEmptyFolder(string path)
        {
            for (var tries = 1; ; tries++)
            {
                try
                {
                    Directory.Delete(path, false);

                    return;
                }
                catch (IOException) when (tries < EmptyFolderTries)
                {
                    Thread.Sleep(100);
                }
            }
        }
    }
}
