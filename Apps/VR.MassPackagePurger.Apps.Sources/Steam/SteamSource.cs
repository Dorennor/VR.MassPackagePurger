/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Globalization;

using VR.MassPackagePurger.Common.Files;
using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Apps.Sources.Steam
{
    /// <summary>
    /// The installed games of all Steam libraries, and Steam itself.
    /// </summary>
    internal sealed class SteamSource : IAppSource
    {
        // Counting would include all games; the client alone takes about 600-800 MB
        private const long ClientSizeKb = 700 * 1024;

        private readonly ISteamEnvironment environment;

        public SteamSource(ISteamEnvironment environment)
        {
            this.environment = environment;
        }

        public AppSourceKind Kind => AppSourceKind.Steam;

        public IReadOnlyList<AppEntry> Read()
        {
            var folder = this.environment.FindInstallationDirectory()?.TrimEnd('\\', '/');

            if (folder is null || !Directory.Exists(folder))
                return [];

            return [.. SteamApps.ListApps(new SteamInstallation(folder)).Select(CreateGame), CreateClient(folder)];
        }

        private static AppEntry CreateGame(SteamAppInfo game)
        {
            var app = new AppEntry
            {
                RawDisplayName = SingleLine.From(game.Name),
                UninstallString = game.UninstallString,
                InstallLocation = game.InstallDirectory,
                UninstallerKind = UninstallerType.Steam,
                IsValid = true,
                IsOrphaned = true,
                RatingId = "Steam App " + game.AppId.ToString(CultureInfo.InvariantCulture),
            };

            if (long.TryParse(game.SizeOnDisk, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bytes))
                app.EstimatedSize = FileSize.FromBytes(bytes);

            return app;
        }

        private static AppEntry CreateClient(string folder)
        {
            var uninstaller = Path.Combine(folder, "uninstall.exe");

            return new()
            {
                RawDisplayName = "Steam",
                Publisher = "Valve Corporation",
                AboutUrl = "http://steampowered.com/",
                RatingId = "Steam",
                InstallLocation = folder,
                InstallDate = Directory.GetCreationTime(folder),
                DisplayIcon = Path.Combine(folder, "Steam.exe"),
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = uninstaller,
                IsValid = File.Exists(uninstaller),
                EstimatedSize = FileSize.FromKilobytes(ClientSizeKb),
            };
        }
    }
}
