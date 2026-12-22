using VR.MassPackagePurger.Models.Startup;

namespace VR.MassPackagePurger.Interfaces.Startup
{
    /// <summary>
    /// The startup manager: every autostart entry of the system and the changes offered on them.
    /// Methods throw on failure (access denied, entry gone); the caller reports per entry.
    /// </summary>
    public interface IStartupService
    {
        /// <summary>
        /// All entries, read fresh each time, with their file icons.
        /// </summary>
        Task<IReadOnlyList<StartupItem>> LoadAsync();

        void SetEnabled(StartupItem item, bool enabled);

        void Delete(StartupItem item);

        void SetAllUsers(StartupItem item, bool allUsers);

        void MoveToRegistry(StartupItem item);

        /// <summary>
        /// A .reg file for registry entries and services, a copy of the link, or the task as XML.
        /// </summary>
        void CreateBackup(StartupItem item, string folder);

        /// <summary>
        /// Opens where the entries are defined: Registry Editor, the Startup folder, Task Scheduler, Services.
        /// </summary>
        void OpenDefinitions(IReadOnlyList<StartupItem> items);

        /// <summary>
        /// Starts the entry's command now (BCU "Run command").
        /// </summary>
        void RunCommand(StartupItem item);
    }
}