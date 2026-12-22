using VR.MassPackagePurger.ViewModels.Uninstall;

namespace VR.MassPackagePurger.UI.Uninstall
{
    /// <summary>
    /// BCU "Prevent system shutdown/restart": answers Windows' end-session query with "no" and registers a reason.
    /// </summary>
    public class ShutdownBlocker : IShutdownBlocker
    {
        public IDisposable Block(string reason)
        {
            return new ShutdownBlock(reason);
        }
    }
}