using VR.MassPackagePurger.Leftovers;

namespace VR.MassPackagePurger.ViewModels.Leftovers
{
    public interface IOrphanScopeDialogService
    {
        /// <summary>
        /// Asks where to look for orphaned folders; null when cancelled.
        /// </summary>
        OrphanLocations? Pick(OrphanLocations current);
    }
}