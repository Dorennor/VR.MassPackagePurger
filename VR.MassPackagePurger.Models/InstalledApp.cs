using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Models
{
    /// <summary>
    /// One installed app as the UI sees it. <see cref="Entry"/> is the BCU entry behind it, kept for uninstall and leftover search.
    /// </summary>
    public class InstalledApp
    {
        public InstalledApp(AppEntry entry)
        {
            this.Entry = entry;
        }

        public AppEntry Entry { get; }

        public required string Name { get; init; }

        public string Publisher { get; init; } = string.Empty;

        public string Version { get; init; } = string.Empty;

        public DateTime? InstallDate { get; init; }

        public InstallDateSource InstallDateSource { get; init; }

        /// <summary>
        /// The time of day of <see cref="InstallDate"/> is known (not just the day).
        /// </summary>
        public bool InstallDateHasTime { get; init; }

        /// <summary>
        /// Size in bytes, null when unknown.
        /// </summary>
        public long? SizeBytes { get; init; }

        public AppSource Source { get; init; }

        public string InstallLocation { get; init; } = string.Empty;

        public string UninstallString { get; init; } = string.Empty;

        public string QuietUninstallString { get; init; } = string.Empty;

        public string RegistryPath { get; init; } = string.Empty;

        public bool Is64Bit { get; init; }

        public bool IsProtected { get; init; }

        public bool IsSystemComponent { get; init; }

        public bool IsUpdate { get; init; }

        public bool IsRegistered { get; init; }

        public bool HasStartupEntries { get; init; }

        public string AboutUrl { get; init; } = string.Empty;

        /// <summary>
        /// <see cref="AboutUrl"/> as a web address (BCU adds http:// to "www." links); null when it is not one.
        /// </summary>
        public Uri? AboutUri { get; init; }

        /// <summary>
        /// Name without version numbers (BCU DisplayNameTrimmed), for online searches.
        /// </summary>
        public string TrimmedName { get; init; } = string.Empty;

        public string InstallSource { get; init; } = string.Empty;

        public string ModifyPath { get; init; } = string.Empty;

        public string UninstallerLocation { get; init; } = string.Empty;

        public string DisplayIcon { get; init; } = string.Empty;

        public string Comment { get; init; } = string.Empty;

        /// <summary>
        /// MSI product code (or bundle GUID); empty when there is none.
        /// </summary>
        public string ProductCode { get; init; } = string.Empty;

        /// <summary>
        /// Installer technology as BCU detects it (MSI, NSIS, Inno Setup, Steam...).
        /// </summary>
        public string UninstallerKind { get; init; } = string.Empty;

        /// <summary>
        /// The uninstaller exists and can run (BCU "Integrity").
        /// </summary>
        public bool IsValid { get; init; }

        public bool IsOrphaned { get; init; }

        public bool IsWebBrowser { get; init; }

        public bool IsTweak { get; init; }

        /// <summary>
        /// x64, x86, ARM64 or empty when unknown.
        /// </summary>
        public string Architecture { get; init; } = string.Empty;

        public IReadOnlyList<AutostartInfo> Autostart { get; init; } = [];

        public int StartupEntryCount { get; init; }

        public int EnabledStartupEntryCount { get; init; }

        /// <summary>
        /// Stable id for per-app user data (notes, hidden apps): the registry key, else name + folder.
        /// </summary>
        public string Key
        {
            get
            {
                if (!string.IsNullOrEmpty(this.RegistryPath))
                    return this.RegistryPath;

                return this.Name + "|" + this.InstallLocation;
            }
        }

        /// <summary>
        /// The app icon BCU extracted (from DisplayIcon or the main exe), null when it found none.
        /// </summary>
        public System.Drawing.Icon? Icon => this.Entry.GetIcon();

        /// <summary>
        /// It has a real uninstaller to run (not just "delete the folder"); BCU's "uninstall from directory" runs these and
        /// removes the rest manually.
        /// </summary>
        /// <summary>
        /// BCU can run it without its own window (a quiet command, MSI, or an uninstaller BCU knows the switches of).
        /// </summary>
        public bool CanUninstallQuietly => this.Entry.QuietUninstallPossible;

        public bool HasRealUninstaller => this.Entry.UninstallPossible && this.Entry.UninstallerKind != UninstallerType.SimpleDelete;
    }
}