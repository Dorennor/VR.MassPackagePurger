using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.ViewModels.Interfaces
{
    public interface IOrphanScopeDialogService
    {
        /// <summary>
        /// Asks where to look for orphaned folders; null when cancelled.
        /// </summary>
        OrphanLocations? Pick(OrphanLocations current);
    }
}