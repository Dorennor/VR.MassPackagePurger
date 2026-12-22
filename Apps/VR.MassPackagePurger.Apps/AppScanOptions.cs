namespace VR.MassPackagePurger.Apps
{
    public sealed class AppScanOptions
    {
        public bool Registry { get; init; } = true;

        /// <summary>
        /// Looks for apps without an uninstaller in the program folders.
        /// </summary>
        public bool Folders { get; init; } = true;

        /// <summary>
        /// Program folders are also found: folders holding several known apps, and "Games" and the like on every drive.
        /// </summary>
        public bool DetectProgramFolders { get; init; }

        public bool RemovableDrives { get; init; }

        /// <summary>
        /// Program folders the user added.
        /// </summary>
        public IReadOnlyList<string> ProgramFolders { get; init; } = [];

        public IReadOnlyCollection<AppSourceKind> Sources { get; init; } = [];

        /// <summary>
        /// Quiet commands are also made for uninstallers without a quiet mode: our helpers click through them.
        /// </summary>
        public bool ClickThrough { get; init; }

        /// <summary>
        /// An uninstaller that no longer reacts to the clicks is ended.
        /// </summary>
        public bool EndStuck { get; init; }
    }
}
