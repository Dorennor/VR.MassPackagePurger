namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// How app details are shown.
    /// </summary>
    public enum DetailsView
    {
        /// <summary>
        /// A panel slides over the list from the right; a click anywhere else or Esc closes it.
        /// </summary>
        SlideOver,

        /// <summary>
        /// A side pane next to the list that follows the selected row (can be hidden).
        /// </summary>
        Docked,

        /// <summary>
        /// No pane; showing details opens the Properties window.
        /// </summary>
        Off,
    }
}