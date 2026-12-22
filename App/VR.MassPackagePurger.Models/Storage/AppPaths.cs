namespace VR.MassPackagePurger.Models.Storage
{
    /// <summary>
    /// Portable layout: everything the app writes lives next to the exe.
    /// </summary>
    public class AppPaths
    {
        public AppPaths(string baseDirectory)
        {
            this.BaseDirectory = baseDirectory;
            this.SettingsFilePath = Path.Combine(baseDirectory, "Settings.json");
            this.OldSettingsFilePath = Path.Combine(baseDirectory, "Settings.old.json");
            this.HistoryFilePath = Path.Combine(baseDirectory, "History.json");
            this.BackupsDirectory = Path.Combine(baseDirectory, "Backups");
            this.LogsDirectory = Path.Combine(baseDirectory, "Logs");
            this.SaveListPath = Path.Combine(baseDirectory, "Cache", "GameSaves.yaml");
            this.UpdatesDirectory = Path.Combine(baseDirectory, "Cache", "Updates");
            this.SelfUninstallerPath = Path.Combine(baseDirectory, "unins000.exe");
        }

        public string BaseDirectory { get; }

        public string SettingsFilePath { get; }

        /// <summary>
        /// The last settings file that could not be read completely, as it was.
        /// </summary>
        public string OldSettingsFilePath { get; }

        public string HistoryFilePath { get; }

        /// <summary>
        /// Registry exports and copies of removed leftovers, one folder per removal.
        /// </summary>
        public string BackupsDirectory { get; }

        public string LogsDirectory { get; }

        /// <summary>
        /// The downloaded list of game saves.
        /// </summary>
        public string SaveListPath { get; }

        /// <summary>
        /// Downloaded installers of newer versions.
        /// </summary>
        public string UpdatesDirectory { get; }

        /// <summary>
        /// The Inno Setup uninstaller; missing in a portable copy.
        /// </summary>
        public string SelfUninstallerPath { get; }
    }
}