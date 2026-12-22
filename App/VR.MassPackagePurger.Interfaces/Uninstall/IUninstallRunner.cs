using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Interfaces.Uninstall
{
    public interface IUninstallRunner
    {
        /// <summary>
        /// Starts uninstalling the apps in the given order (one or several at a time, per settings). Protected and invalid entries are marked and skipped.
        /// </summary>
        IUninstallSession Start(IReadOnlyList<UninstallRequest> requests);
    }
}