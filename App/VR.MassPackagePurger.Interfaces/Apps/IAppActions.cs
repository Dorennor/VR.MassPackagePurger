using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Interfaces.Apps
{
    /// <summary>
    /// BCU's "Basic / Advanced operations" on apps (context menu). Failures throw; the caller shows the message.
    /// </summary>
    public interface IAppActions
    {
        /// <summary>
        /// Starts the app's own "Change" command (ModifyPath) without waiting for it.
        /// </summary>
        void Modify(InstalledApp app);

        void RunMsiExec(InstalledApp app, MsiAction action);

        /// <summary>
        /// Writes a new DisplayName into the app's uninstall key. False when the name is empty or has invalid characters.
        /// </summary>
        bool Rename(InstalledApp app, string newName);

        /// <summary>
        /// Deletes the app's uninstall registry key (the app itself stays on disk).
        /// </summary>
        void DeleteRegistryKey(InstalledApp app);

        /// <summary>
        /// Exports the uninstall keys to one .reg file. False when nothing could be exported.
        /// </summary>
        bool ExportRegistry(string fileName, IEnumerable<InstalledApp> apps);

        /// <summary>
        /// Disables every enabled autostart entry of the apps; returns how many were disabled.
        /// </summary>
        int DisableAutostart(IEnumerable<InstalledApp> apps);

        /// <summary>
        /// The app's executables, most likely main executable first (BCU's search).
        /// </summary>
        IReadOnlyList<string> GetExecutables(InstalledApp app);

        /// <summary>
        /// Folders offered for "Take ownership": install and uninstaller folders that exist.
        /// </summary>
        IReadOnlyList<string> GetOwnershipFolders(IEnumerable<InstalledApp> apps);

        /// <summary>
        /// takeown + icacls (Administrators: full control) in a console window that stays open to show the result.
        /// </summary>
        void TakeOwnership(string folder);
    }
}