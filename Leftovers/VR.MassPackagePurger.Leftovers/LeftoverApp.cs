
using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// What is known about an app whose leftovers are searched, or that is still installed and keeps its files.
    /// </summary>
    public sealed class LeftoverApp
    {
        public required string Name { get; init; }

        /// <summary>
        /// The name without the version, compared with folder and key names.
        /// </summary>
        public required string ProductName { get; init; }

        /// <summary>
        /// Without "Inc.", "Ltd." and the like; empty when unknown.
        /// </summary>
        public string Publisher { get; init; } = string.Empty;

        /// <summary>
        /// The app's own folder; null when unknown or when it is a folder many apps share (a drive, Program Files).
        /// </summary>
        public string? InstallLocation { get; init; }

        public string? UninstallerLocation { get; init; }

        public string? UninstallerFile { get; init; }

        public InstallerKind Installer { get; init; }

        /// <summary>
        /// Windows Installer product code.
        /// </summary>
        public Guid ProductCode { get; init; }

        /// <summary>
        /// Full path of the key in the list of installed apps.
        /// </summary>
        public string? RegistryPath { get; init; }

        public string? SteamAppId { get; init; }

        public string? StoreAppId { get; init; }

        /// <summary>
        /// Paths of the app's programs, as of the last scan.
        /// </summary>
        public IReadOnlyList<string> Executables { get; init; } = [];

        public IReadOnlyList<StartupEntry> StartupEntries { get; init; } = [];

        /// <summary>
        /// Folders the app's source knows of that no search would find.
        /// </summary>
        public IReadOnlyList<string> ExtraFolders { get; init; } = [];

        /// <summary>
        /// Commands that finish the removal, such as taking the app off a package manager's list.
        /// </summary>
        public IReadOnlyList<ProgramCommand> CleanupCommands { get; init; } = [];

        public override string ToString()
        {
            return this.Name;
        }
    }
}
