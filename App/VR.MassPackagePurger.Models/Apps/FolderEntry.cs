namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// A file or folder with everything below it.
    /// </summary>
    public sealed class FolderEntry
    {
        public FolderEntry(string path, bool isFolder, bool isLink, long size, IReadOnlyList<FolderEntry> children)
        {
            this.Path = path;
            this.Name = System.IO.Path.GetFileName(path);
            this.IsFolder = isFolder;
            this.IsLink = isLink;
            this.Size = size;
            this.Children = children;
        }

        public string Path { get; }

        public string Name { get; }

        public bool IsFolder { get; }

        /// <summary>
        /// A junction or symbolic link: what it points to is not part of the folder and is never deleted.
        /// </summary>
        public bool IsLink { get; }

        public long Size { get; }

        public IReadOnlyList<FolderEntry> Children { get; }
    }
}
