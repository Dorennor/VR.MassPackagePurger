using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Native.Shell;
using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Services.Leftovers
{
    /// <summary>
    /// What the leftover search needs to know about an app of the list.
    /// </summary>
    public static class LeftoverAppFactory
    {
        public static LeftoverApp Create(AppEntry entry, IReadOnlyList<string> programFiles, AppTraces? traces = null)
        {
            traces ??= AppTraces.None;

            var installer = GetInstaller(entry.UninstallerKind);
            string? steamAppId = null;
            string? storeAppId = null;

            if (installer == InstallerKind.Steam)
                steamAppId = string.Concat((entry.RatingId ?? string.Empty).Where(char.IsAsciiDigit));

            if (installer == InstallerKind.StoreApp)
                storeAppId = entry.RatingId;

            return new()
            {
                Name = entry.DisplayName,
                ProductName = entry.DisplayNameTrimmed,
                Publisher = entry.PublisherTrimmed,
                Signer = traces.Signer,
                InstalledAt = traces.InstalledAt,
                Version = entry.DisplayVersion,
                InstallLocation = GetOwnFolder(entry.InstallLocation, programFiles),
                UninstallerLocation = GetOwnFolder(entry.UninstallerLocation, programFiles),
                UninstallerFile = entry.UninstallerFullFilename,
                Installer = installer,
                ProductCode = entry.BundleProviderKey,
                RegistryPath = entry.RegistryPath,
                SteamAppId = steamAppId,
                StoreAppId = storeAppId,
                Executables = [.. entry.GetSortedExecutables()],
                Places = traces.Places,
                ProgramNames = traces.ProgramNames ?? new HashSet<string>(),
                StartupEntries = [.. entry.StartupEntries ?? []],
                ExtraFolders = [.. entry.ExtraLeftoverFolders],
                CleanupCommands = [.. entry.CleanupCommands],
            };
        }

        /// <summary>
        /// Some apps name a drive or Program Files as their folder; taking that literally would make everything in it theirs.
        /// </summary>
        private static string? GetOwnFolder(string? path, IReadOnlyList<string> programFiles)
        {
            var folder = path?.Trim().Trim('"');

            if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder) || SystemFolders.HoldsKnownFolder(folder))
                return null;

            if (programFiles.Any(shared => TargetFolders.IsInside(folder, shared)))
                return null;

            return folder;
        }

        private static InstallerKind GetInstaller(UninstallerType type)
        {
            switch (type)
            {
                case UninstallerType.Msiexec:
                    return InstallerKind.WindowsInstaller;

                case UninstallerType.InstallShield:
                    return InstallerKind.InstallShield;

                case UninstallerType.InnoSetup:
                case UninstallerType.Nsis:
                    return InstallerKind.SingleFile;

                case UninstallerType.Steam:
                    return InstallerKind.Steam;

                case UninstallerType.StoreApp:
                    return InstallerKind.StoreApp;

                default:
                    return InstallerKind.Other;
            }
        }
    }
}