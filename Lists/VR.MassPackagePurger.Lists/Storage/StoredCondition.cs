using System.Xml.Serialization;

namespace VR.MassPackagePurger.Lists.Storage
{
    /// <summary>
    /// A condition as it is written in a list file. Public only because <see cref="XmlSerializer"/> requires it.
    /// </summary>
    [XmlType("FilterCondition")]
    public class StoredCondition
    {
        public bool InvertResults { get; set; }

        public StoredComparison ComparisonMethod { get; set; } = StoredComparison.Any;

        public string? FilterText { get; set; }

        public string? TargetPropertyId { get; set; }

        public bool Enabled { get; set; } = true;
    }
}
