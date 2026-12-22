using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Properties;

namespace VR.MassPackagePurger.Interfaces.Apps
{
    /// <summary>
    /// Reads a Properties tab fresh each time (registry and files may have changed; nothing is cached).
    /// </summary>
    public interface IAppPropertiesReader
    {
        PropertyPageResult Read(InstalledApp app, PropertyPage page);
    }
}