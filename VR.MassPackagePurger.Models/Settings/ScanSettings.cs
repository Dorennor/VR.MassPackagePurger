namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// Where the scan looks for apps (BCU's "Scanning" settings). Read before every scan.
    /// </summary>
    public class ScanSettings
    {
        public bool Registry { get; set; } = true;

        /// <summary>
        /// Program folders without a registered uninstaller (orphans).
        /// </summary>
        public bool Drives { get; set; } = true;

        /// <summary>
        /// BCU's built-in uninstallers and tweaks.
        /// </summary>
        public bool PreDefined { get; set; } = true;

        public bool Steam { get; set; } = true;

        public bool StoreApps { get; set; } = true;

        public bool WindowsFeatures { get; set; } = true;

        public bool WindowsUpdates { get; set; } = true;

        public bool Chocolatey { get; set; } = true;

        public bool Scoop { get; set; } = true;

        public bool Oculus { get; set; } = true;

        /// <summary>
        /// Finds program folders besides Program Files (e.g. D:\Games) from the install locations of known apps.
        /// </summary>
        public bool AutoDetectProgramFolders { get; set; } = true;

        public bool ScanRemovableDrives { get; set; }

        /// <summary>
        /// Extra folders that hold program folders (searched for orphans).
        /// </summary>
        public List<string> CustomProgramFolders { get; set; } = [];
    }
}