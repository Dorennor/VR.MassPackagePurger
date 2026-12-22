using VR.MassPackagePurger.Models.Filtering;

namespace VR.MassPackagePurger.Models.Lists
{
    /// <summary>
    /// One condition of an uninstall list filter (BCU FilterCondition).
    /// </summary>
    public class ListCondition
    {
        public string Text { get; set; } = string.Empty;

        public SearchComparison Comparison { get; set; } = SearchComparison.Contains;

        /// <summary>
        /// BCU property name (e.g. DisplayName); empty = all text properties.
        /// </summary>
        public string TargetId { get; set; } = string.Empty;

        public bool Invert { get; set; }

        public bool Enabled { get; set; } = true;
    }
}