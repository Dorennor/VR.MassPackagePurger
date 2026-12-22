namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// How the app list reacts to the mouse and keyboard (BCU "Misc" interface settings).
    /// </summary>
    public class InterfaceSettings
    {
        public const double DefaultTreemapHeight = 124;

        private const double OldTreemapHeight = 140;

        public DoubleClickAction DoubleClick { get; set; } = DoubleClickAction.ShowDetails;

        public DetailsView DetailsView { get; set; } = DetailsView.SlideOver;

        /// <summary>
        /// Open Default.bcul at start when it exists (BCU "Automatically load the default uninstall list").
        /// </summary>
        public bool AutoLoadDefaultList { get; set; }

        /// <summary>
        /// Ask GitHub for a newer version at start. Installing one always takes a click.
        /// </summary>
        public bool CheckForUpdates { get; set; } = true;

        /// <summary>
        /// BCU "Select using checkboxes": off hides the check boxes and operations work on the selected rows.
        /// </summary>
        public bool UseCheckboxes { get; set; } = true;

        /// <summary>
        /// BCU "Show items in groups": groups by the sort column (first letter for names). On by default (user, 2026-12-18).
        /// </summary>
        public bool ShowGroups { get; set; } = true;

        /// <summary>
        /// BCU "Highlight certified uninstallers": verified / unverified signatures in their own colors.
        /// </summary>
        public bool HighlightCertified { get; set; }

        /// <summary>
        /// BCU "Highlight missing uninstallers": apps whose uninstaller is gone are greyed out.
        /// </summary>
        public bool HighlightMissing { get; set; } = true;

        /// <summary>
        /// BCU "Highlight special uninstallers": unregistered apps and store / Steam / feature / package-manager entries.
        /// </summary>
        public bool HighlightSpecial { get; set; }

        /// <summary>
        /// BCU "Color-blind mode": a highlight palette that stays apart for red-green color blindness.
        /// </summary>
        public bool ColorBlindMode { get; set; }

        /// <summary>
        /// Last pattern of Copy → Advanced (BCU AdvancedClipboardCopy).
        /// </summary>
        public string CopyPattern { get; set; } = "{DisplayName} {DisplayVersion}";

        public bool CopyPatternUnescape { get; set; }

        /// <summary>
        /// BCU View → Show treemap. On by default since 0.6.0.
        /// </summary>
        public bool ShowTreemap { get; set; } = true;

        /// <summary>
        /// Treemap height in device-independent pixels (it scales with the display). The default fits two rows of tiles with
        /// two lines of name and the size; a height the user dragged is kept.
        /// </summary>
        public double TreemapHeight { get; set; } = DefaultTreemapHeight;

        /// <summary>
        /// False in files from before 0.6.0, where the treemap was off and higher by default: they get the new defaults once.
        /// </summary>
        public bool HasTreemapDefaults { get; set; }

        public void Normalize()
        {
            if (this.HasTreemapDefaults)
                return;

            this.HasTreemapDefaults = true;
            this.ShowTreemap = true;

            if (this.TreemapHeight == OldTreemapHeight)
                this.TreemapHeight = DefaultTreemapHeight;
        }
    }
}