using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Interfaces.Apps
{
    /// <summary>
    /// BCU's running-process check: processes whose executable or loaded modules lie in the folders about to be removed.
    /// </summary>
    public interface IProcessInspector
    {
        /// <param name="folders">Install / uninstaller folders, or leftover folders.</param>
        /// <param name="skipSteam">Steam itself is left alone when it is needed to uninstall Steam games.</param>
        Task<IReadOnlyList<RunningProcess>> FindAsync(IReadOnlyList<string> folders, bool skipSteam);

        /// <summary>
        /// Asks the process to close (main window); false when it has no window to ask.
        /// </summary>
        bool Close(int processId);

        /// <summary>
        /// Ends the process and its children.
        /// </summary>
        void Kill(int processId);
    }
}