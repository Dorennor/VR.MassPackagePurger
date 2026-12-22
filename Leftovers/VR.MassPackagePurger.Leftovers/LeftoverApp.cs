using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Scoring;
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
        /// <see cref="ProductName"/> with a number that is part of the name, not the version: "Hitman 2".
        /// </summary>
        public string FullName
        {
            get
            {
                const int longestNumber = 4;

                var name = this.Name.Trim();
                var (text, number) = NumberedName.Split(name);

                // "foobar2000 2.25": the version goes, the number stays
                if (NumberedName.IsVersion(number, this.Version))
                {
                    name = text;
                    (text, number) = NumberedName.Split(name);
                }

                if (number.Length is 0 or > longestNumber || number.Contains('.') || !NameKey.AreEqual(text, this.ProductName))
                    return this.ProductName;

                return name;
            }
        }

        /// <summary>
        /// Without "Inc.", "Ltd." and the like; empty when unknown.
        /// </summary>
        public string Publisher { get; init; } = string.Empty;

        /// <summary>
        /// Whose certificate signed its programs, shortened like <see cref="Publisher"/>; empty when unknown.
        /// </summary>
        public string Signer { get; init; } = string.Empty;

        /// <summary>
        /// When its folder was created, in UTC.
        /// </summary>
        public DateTime? InstalledAt { get; init; }

        public string? Version { get; init; }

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

        /// <summary>
        /// Where the app keeps its data by its own word, read while it was still installed.
        /// </summary>
        public IReadOnlyList<AppPlace> Places { get; init; } = [];

        /// <summary>
        /// What its programs are called (<see cref="Places.ProgramNames"/>), read while it was still installed.
        /// </summary>
        public IReadOnlySet<string> ProgramNames { get; init; } = new HashSet<string>();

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