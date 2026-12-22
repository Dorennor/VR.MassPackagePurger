/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Security;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// A folder read at most once in a search, however many apps are searched for.
    /// </summary>
    internal sealed class FolderNode
    {
        private readonly Lazy<IReadOnlyList<FolderNode>> children;
        private readonly Lazy<bool> hasFiles;

        public FolderNode(DirectoryInfo folder)
        {
            this.Folder = folder;
            this.Name = Path.GetFileNameWithoutExtension(folder.Name);
            this.IsKnown = SystemFolders.IsKnown(folder.FullName);
            this.children = new(this.ReadChildren);
            this.hasFiles = new(this.ReadHasFiles);
        }

        public DirectoryInfo Folder { get; }

        /// <summary>
        /// Without what looks like an extension.
        /// </summary>
        public string Name { get; }

        public bool IsKnown { get; }

        /// <summary>
        /// Subfolders that may belong to apps (no system folders); none when unreadable.
        /// </summary>
        public IReadOnlyList<FolderNode> Children => this.children.Value;

        /// <summary>
        /// Something that <see cref="Children"/> doesn't show is in it: files, system folders, or it can't be read.
        /// </summary>
        public bool HasOtherContent => this.hasFiles.Value;

        private IReadOnlyList<FolderNode> ReadChildren()
        {
            try
            {
                return [.. this.Folder.GetDirectories().Where(child => !SystemFolders.IsSystem(child)).Select(child => new FolderNode(child))];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                AppLog.For(typeof(FolderNode)).LogDebug("{Folder} can't be searched: {Reason}", this.Folder.FullName, ex.Message);

                return [];
            }
        }

        private bool ReadHasFiles()
        {
            try
            {
                return this.Folder.EnumerateFiles().Any() || this.Folder.EnumerateDirectories().Count() != this.Children.Count;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return true;
            }
        }
    }
}
