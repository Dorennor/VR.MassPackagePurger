using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Interfaces.Uninstall
{
    /// <summary>
    /// Clicks through an uninstaller that has no quiet mode.
    /// </summary>
    public interface IUninstallAutomation
    {
        /// <summary>
        /// Raised on worker threads.
        /// </summary>
        event EventHandler<AutomationUpdate>? Updated;

        /// <summary>
        /// Waits for the core to name processes instead of running one uninstaller.
        /// </summary>
        bool IsDaemon { get; }

        /// <summary>
        /// The uninstaller command being clicked through; empty for the daemon.
        /// </summary>
        string Target { get; }

        /// <summary>
        /// Keeps the uninstaller's windows out of sight (moved to the screen corner).
        /// </summary>
        bool HideUninstallerWindows { get; set; }

        /// <summary>
        /// Exit code of the helper once the automation is over (0 = success, else a Win32 error).
        /// </summary>
        int ExitCode { get; }

        void Start();

        void Abort();
    }
}
