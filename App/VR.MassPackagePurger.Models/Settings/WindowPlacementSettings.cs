namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// Normal (restored) bounds in device-independent pixels plus whether the window was maximized. A window closed while
    /// minimized keeps the state it had before minimizing.
    /// </summary>
    public class WindowPlacementSettings
    {
        /// <summary>
        /// Wide enough for the size fields and unit lists; was 230 before 2026-12-16.
        /// </summary>
        public const double DefaultFilterPaneWidth = 260;

        public double? Left { get; set; }

        public double? Top { get; set; }

        public double? Width { get; set; }

        public double? Height { get; set; }

        public bool IsMaximized { get; set; } = true;

        public double FilterPaneWidth { get; set; } = WindowPlacementSettings.DefaultFilterPaneWidth;

        public double DetailsPaneWidth { get; set; } = 340;
    }
}