using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// Settings.json next to the exe. Missing values get the defaults below, so older files keep working.
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// UI language; applied at startup.
        /// </summary>
        public AppLanguage Language { get; set; } = AppLanguage.English;

        public AppTheme Theme { get; set; } = AppTheme.System;

        public AccentPreset Accent { get; set; } = AccentPreset.Windows;

        /// <summary>
        /// The first-run setup wizard was finished or skipped (BCU FirstStartBox); Help → Setup wizard opens it again.
        /// </summary>
        public bool SetupDone { get; set; }

        /// <summary>
        /// App list columns: visibility, width and order. Columns missing here use their defaults.
        /// </summary>
        public List<ColumnSettings> Columns { get; set; } = [];

        public string SortColumn { get; set; } = "Name";

        public bool SortDescending { get; set; }

        public WindowPlacementSettings Window { get; set; } = new();

        public FilterSettings Filters { get; set; } = new();

        public bool ShowFilterPane { get; set; } = true;

        public bool ShowDetailsPane { get; set; } = true;

        /// <summary>
        /// Folders that are never offered as leftovers and never deleted (mod managers, game saves...), on top of the built-in list.
        /// </summary>
        public List<string> ProtectedPaths { get; set; } = [];

        /// <summary>
        /// Built-in protected folders the user turned off.
        /// </summary>
        public List<string> DisabledBuiltInProtectedPaths { get; set; } = [];

        /// <summary>
        /// The user's own note per app (BCU "Custom note"), keyed by <see cref="Models.InstalledApp.Key"/>.
        /// </summary>
        public Dictionary<string, string> Notes { get; set; } = [];

        public InterfaceSettings Interface { get; set; } = new();

        public ScanSettings Scan { get; set; } = new();

        public UninstallSettings Uninstall { get; set; } = new();

        public LeftoverSettings Leftovers { get; set; } = new();

        public void Normalize()
        {
            this.Window ??= new();

            // The old default pane width, never dragged: move to the new, wider default.
            if (this.Window.FilterPaneWidth == 230)
                this.Window.FilterPaneWidth = WindowPlacementSettings.DefaultFilterPaneWidth;
            this.Filters ??= new();
            this.Notes ??= [];
            this.Interface ??= new();
            this.Scan ??= new();
            this.Scan.CustomProgramFolders ??= [];
            this.Uninstall ??= new();
            this.Uninstall.BeforeCommands ??= string.Empty;
            this.Uninstall.AfterCommands ??= string.Empty;
            this.Uninstall.MaxConcurrent = Math.Clamp(this.Uninstall.MaxConcurrent, 1, 8);
            this.Leftovers ??= new();
            this.Leftovers.BackupDirectory ??= string.Empty;

            // Settings from before Ask/Always/Never: an "off" becomes Never, then the old field is dropped.
            if (this.Leftovers.SearchAfterUninstall == false)
                this.Leftovers.SearchAfter = AskMode.Never;

            if (this.Leftovers.BackupRegistry == false)
                this.Leftovers.RegistryBackup = AskMode.Never;

            this.Leftovers.SearchAfterUninstall = null;
            this.Leftovers.BackupRegistry = null;
            this.Filters.HiddenSources ??= [];
            this.Filters.ColumnFilters ??= [];
            this.Columns ??= [];
            this.SortColumn ??= "Name";
            this.ProtectedPaths ??= [];
            this.DisabledBuiltInProtectedPaths ??= [];
        }
    }
}