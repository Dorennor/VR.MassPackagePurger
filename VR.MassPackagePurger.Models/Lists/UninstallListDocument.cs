namespace VR.MassPackagePurger.Models.Lists
{
    /// <summary>
    /// An uninstall list (BCU .bcul): an app is shown when an include filter matches and no exclude filter does.
    /// </summary>
    public class UninstallListDocument
    {
        /// <summary>
        /// A list that is switched off selects nothing.
        /// </summary>
        public bool Enabled { get; set; } = true;

        public List<ListFilter> Filters { get; set; } = [];
    }
}