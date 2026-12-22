using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// BCU takes InstallDate as written and, when YYYYMMDD has a month over 12, silently retries it as YYYYDDMM. Squirrel apps
    /// (Discord...) write minutes instead of the month ("20262912"), which turns into a future date. Such values, future dates
    /// and dates before <see cref="EarliestPlausible"/> are rejected here, and the creation time of the app's files is used instead.
    /// </summary>
    public class InstallDateResolver : IInstallDateResolver
    {
        public static readonly DateTime EarliestPlausible = new(1995, 1, 1);

        private readonly IFileTimes fileTimes;
        private readonly TimeProvider timeProvider;
        private readonly HelperPrograms helpers;

        public InstallDateResolver(IFileTimes fileTimes, TimeProvider timeProvider, HelperPrograms helpers)
        {
            this.helpers = helpers;
            this.fileTimes = fileTimes;
            this.timeProvider = timeProvider;
        }

        public InstallDateResult Resolve(DateTime reported, string? rawRegistryValue, string? uninstallerPath, string? installLocation,
            DateTime? registryKeyWriteTime = null)
        {
            // Our helpers remove what has no uninstaller of its own (tweaks, updates): their date is that of our installation.
            if (this.helpers.All.Contains(uninstallerPath, StringComparer.OrdinalIgnoreCase))
                uninstallerPath = null;

            var fromFolder = this.fileTimes.GetDirectoryCreationTime(installLocation);

            // An uninstaller outside the app's folder is a shared one (Steam games: steam.exe); its creation time says when
            // that tool was installed, not the app.
            DateTime? fromUninstaller = null;
            if (string.IsNullOrEmpty(installLocation) || IsInside(uninstallerPath, installLocation))
                fromUninstaller = this.fileTimes.GetFileCreationTime(uninstallerPath);

            if (this.IsPlausible(reported) && !IsGuessedRegistryValue(rawRegistryValue) && !this.IsBcuGuess(reported, rawRegistryValue, uninstallerPath, installLocation))
            {
                if (reported.TimeOfDay != TimeSpan.Zero)
                    return new(reported, InstallDateSource.Reported, true);

                // The registry value has only the day. A time stamp from the same day (uninstall key written, uninstaller or
                // folder created) gives the time, so apps installed on one day sort in install order.
                foreach (var candidate in new[] { registryKeyWriteTime, fromUninstaller, fromFolder })
                {
                    if (candidate is { } time && time.Date == reported.Date)
                        return new(time, InstallDateSource.Reported, true);
                }

                return new(reported, InstallDateSource.Reported);
            }

            if (fromUninstaller is { } uninstallerTime && this.IsPlausible(uninstallerTime))
                return new(uninstallerTime, InstallDateSource.FileTime, true);

            if (fromFolder is { } folderTime && this.IsPlausible(folderTime))
                return new(folderTime, InstallDateSource.FileTime, true);

            return InstallDateResult.Unknown;
        }

        /// <summary>
        /// True for an 8-digit YYYYMMDD value whose month is not 1-12: BCU then guessed the order, and the result can't be trusted.
        /// </summary>
        internal static bool IsGuessedRegistryValue(string? raw)
        {
            if (raw is null || raw.Length != 8 || !raw.All(char.IsAsciiDigit))
                return false;

            var month = int.Parse(raw.AsSpan(4, 2));

            return month is < 1 or > 12;
        }

        private static bool IsInside(string? path, string folder)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            var root = folder.TrimEnd('\\') + "\\";

            return path.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Without an InstallDate value BCU fills in the folder's LAST WRITE time (changes with every update/patch: all Steam
        /// games showed the day of their last update) or the creation time of a shared uninstaller. Neither is an install
        /// date; the folder creation time is used instead.
        /// </summary>
        private bool IsBcuGuess(DateTime reported, string? rawRegistryValue, string? uninstallerPath, string? installLocation)
        {
            if (!string.IsNullOrEmpty(rawRegistryValue))
                return false;

            if (this.fileTimes.GetDirectoryLastWriteTime(installLocation) == reported)
                return true;

            return !string.IsNullOrEmpty(installLocation) && !IsInside(uninstallerPath, installLocation)
                && this.fileTimes.GetFileCreationTime(uninstallerPath) == reported;
        }

        private bool IsPlausible(DateTime date)
        {
            if (date < EarliestPlausible)
                return false;

            var tomorrow = this.timeProvider.GetLocalNow().Date.AddDays(1);

            return date < tomorrow;
        }
    }
}