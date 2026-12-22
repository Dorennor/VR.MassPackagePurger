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
            this.BackupsDirectory = Path.Combine(baseDirectory, "Backups");
            this.LogsDirectory = Path.Combine(baseDirectory, "Logs");
            this.SaveListPath = Path.Combine(baseDirectory, "Cache", "GameSaves.yaml");
        }

        public string BaseDirectory { get; }

        public string SettingsFilePath { get; }

        /// <summary>
        /// Registry exports and copies of removed leftovers, one folder per removal.
        /// </summary>
        public string BackupsDirectory { get; }

        public string LogsDirectory { get; }

        /// <summary>
        /// The downloaded list of game saves.
        /// </summary>
        public string SaveListPath { get; }
    }
}