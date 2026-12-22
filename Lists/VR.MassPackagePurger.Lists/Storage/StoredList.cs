using System.Xml.Serialization;

namespace VR.MassPackagePurger.Lists.Storage
{
    /// <summary>
    /// The root of a list file. Public only because <see cref="XmlSerializer"/> requires it.
    /// </summary>
    [XmlRoot(RootName)]
    public class StoredList
    {
        public const string RootName = "UninstallList";

        public List<StoredFilter> Filters { get; set; } = [];

        public bool Enabled { get; set; } = true;
    }
}
