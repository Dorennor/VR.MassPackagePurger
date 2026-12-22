namespace VR.MassPackagePurger.Models.Lists
{
    /// <summary>
    /// A named include or exclude rule of an uninstall list; it matches when all its conditions match (BCU Filter).
    /// </summary>
    public class ListFilter
    {
        public string Name { get; set; } = string.Empty;

        public bool Exclude { get; set; }

        public bool Enabled { get; set; } = true;

        public List<ListCondition> Conditions { get; set; } = [];
    }
}