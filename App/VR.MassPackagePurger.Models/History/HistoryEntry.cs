namespace VR.MassPackagePurger.Models.History
{
    /// <summary>
    /// One finished run of the uninstall window.
    /// </summary>
    public record HistoryEntry
    {
        public DateTimeOffset Date { get; init; }

        /// <summary>
        /// Empty for a clean-up of folders that belong to no app.
        /// </summary>
        public IReadOnlyList<HistoryApp> Apps { get; init; } = [];

        /// <summary>
        /// Size of the removed apps.
        /// </summary>
        public long AppsBytes { get; init; }

        public int LeftoversRemoved { get; init; }

        public long LeftoversBytes { get; init; }

        /// <summary>
        /// Folder with the saved registry items; empty when nothing was saved.
        /// </summary>
        public string BackupDirectory { get; init; } = string.Empty;
    }
}