using System.Xml.Serialization;

namespace VR.MassPackagePurger.Lists.Storage
{
    /// <summary>
    /// A filter as it is written in a list file. Public only because <see cref="XmlSerializer"/> requires it.
    /// </summary>
    [XmlType("Filter")]
    public class StoredFilter
    {
        public string? Name { get; set; }

        public bool Exclude { get; set; }

        public List<StoredCondition> ComparisonEntries { get; set; } = [];

        public bool Enabled { get; set; } = true;
    }
}
