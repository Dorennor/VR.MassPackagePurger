using VR.MassPackagePurger.Leftovers;

namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// Leftover search and removal (BCU's junk settings).
    /// </summary>
    public class LeftoverSettings
    {
        /// <summary>
        /// Search for leftovers after uninstalling: always, never, or ask each time (BCU "Search for junk after uninstalling").
        /// </summary>
        public AskMode SearchAfter { get; set; } = AskMode.Always;

        /// <summary>
        /// Old on/off form of <see cref="SearchAfter"/>; read once by <see cref="AppSettings.Normalize"/>, then dropped.
        /// </summary>
        public bool? SearchAfterUninstall { get; set; }

        /// <summary>
        /// Items at or above this confidence are checked in the review list.
        /// </summary>
        public LeftoverConfidence PreselectFrom { get; set; } = LeftoverConfidence.Good;

        /// <summary>
        /// Also lists items BCU rates as risky (shown unchecked).
        /// </summary>
        public bool ShowRisky { get; set; } = true;

        /// <summary>
        /// Downloads the public list of game saves about once a week, so that saves are recognized.
        /// </summary>
        public bool UseSaveList { get; set; } = true;

        /// <summary>
        /// Export registry leftovers to .reg files before deleting them: always, never, or ask (files always go to the Recycle Bin).
        /// </summary>
        public AskMode RegistryBackup { get; set; } = AskMode.Always;

        /// <summary>
        /// Old on/off form of <see cref="RegistryBackup"/>; read once by <see cref="AppSettings.Normalize"/>, then dropped.
        /// </summary>
        public bool? BackupRegistry { get; set; }

        /// <summary>
        /// Folder for the .reg backups; empty = the app's data folder.
        /// </summary>
        public string BackupDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Where Tools → Find orphaned folders looks (remembered between runs).
        /// </summary>
        public OrphanLocations OrphanLocations { get; set; } = OrphanLocations.All;
    }
}