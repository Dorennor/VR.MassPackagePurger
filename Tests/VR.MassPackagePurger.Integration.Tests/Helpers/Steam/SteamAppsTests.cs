using System.Reflection;

using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Steam
{
    /// <summary>
    /// Reading installed Steam apps from manifests, on a fake library.
    /// </summary>
    public class SteamAppsTests
    {
        private SteamLibraryFixture steam = null!;

        [SetUp]
        public void CreateSteam()
        {
            this.steam = new SteamLibraryFixture();
        }

        [TearDown]
        public void DeleteSteam()
        {
            this.steam.Dispose();
        }

        [Test]
        public void IdsFromAllLibrariesSortedOnce()
        {
            var games = this.steam.AddLibrary("Games");
            this.steam.AddApp(games, 570, "Dota 2", "dota 2 beta");
            this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2");
            this.steam.AddApp(games, 440, "Team Fortress 2", "Team Fortress 2");
            File.WriteAllText(Path.Combine(games, "appmanifest_notanid.acf"), string.Empty);

            Assert.That(SteamApps.ListAppIds(this.Installation()), Is.EqualTo((int[])[440, 570]));
        }

        [Test]
        public void InfoFromTheManifestAndFolders()
        {
            var manifest = this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2", 26214400);
            var download = SteamLibraryFixture.AddFolder(this.steam.MainApps, "downloading", "440");
            var workshop = SteamLibraryFixture.AddFolder(this.steam.MainApps, "workshop", "content", "440");
            var workshopManifest = Path.Combine(this.steam.MainApps, "workshop", "appworkshop_440.acf");
            File.WriteAllText(workshopManifest, "\"AppWorkshop\"");

            var app = SteamApps.ListApps(this.Installation()).Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.AppId, Is.EqualTo(440));
                Assert.That(app.Name, Is.EqualTo("Team Fortress 2"));
                Assert.That(app.SizeOnDisk, Is.EqualTo("26214400"));
                Assert.That(app.UninstallString, Is.EqualTo($"\"{Path.Combine(this.steam.SteamDirectory, "Steam.exe")}\" steam://uninstall/440"));
                Assert.That(app.ManifestPath, Is.EqualTo(manifest).IgnoreCase);
                Assert.That(app.InstallDirectory, Is.EqualTo(Path.Combine(this.steam.MainApps, "common", "Team Fortress 2")).IgnoreCase);
                Assert.That(app.DownloadDirectory, Is.EqualTo(download).IgnoreCase);
                Assert.That(app.WorkshopDirectory, Is.EqualTo(workshop).IgnoreCase);
                Assert.That(app.WorkshopManifestPath, Is.EqualTo(workshopManifest).IgnoreCase);
            });
        }

        [Test]
        public void NoNameMeansTheInstallFolderName()
        {
            this.steam.AddApp(this.steam.MainApps, 228980, null, "Steamworks Shared");

            Assert.That(SteamApps.FromAppId(this.Installation(), 228980).Name, Is.EqualTo("Steamworks Shared"));
        }

        [Test]
        public void MissingGameFolderIsNoInstallDirectory()
        {
            this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2", withFolder: false);

            var app = SteamApps.FromAppId(this.Installation(), 440);

            Assert.Multiple(() =>
            {
                Assert.That(app.InstallDirectory, Is.Null);
                Assert.That(app.DownloadDirectory, Is.Null);
                Assert.That(app.WorkshopDirectory, Is.Null);
            });
        }

        [Test]
        public void FindsTheAppInAnyLibrary()
        {
            var games = this.steam.AddLibrary("Games");
            this.steam.AddApp(games, 570, "Dota 2", "dota 2 beta");

            Assert.That(SteamApps.FromAppId(this.Installation(), 570).InstallDirectory, Is.EqualTo(Path.Combine(games, "common", "dota 2 beta")));
        }

        [Test]
        public void UnknownAppIsAnArgumentError()
        {
            Assert.Throws<ArgumentException>(() => SteamApps.FromAppId(this.Installation(), 1));
        }

        [Test]
        public void ManifestValueIsTheLastQuotedPart()
        {
            string[] lines = ["\"AppState\"", "{", "\t\"name\"\t\t\"Half-Life 2\"", "\t\"SizeOnDisk\"\t\t\"42\"", "}"];

            Assert.Multiple(() =>
            {
                Assert.That(SteamApps.GetManifestValue(lines, "name"), Is.EqualTo("Half-Life 2"));
                Assert.That(SteamApps.GetManifestValue(lines, "sizeondisk"), Is.EqualTo("42"));
                Assert.That(SteamApps.GetManifestValue(lines, "installdir"), Is.Null);
            });
        }

        [Test]
        public void PrintedPropertiesKeepTheirNamesAndOrder()
        {
            // SteamHelper.exe prints these by reflection: a script may read them by name.
            var names = typeof(SteamAppInfo).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(property => property.Name);

            Assert.That(names, Is.EqualTo((string[])
            [
                "AppId", "Name", "SizeOnDisk", "UninstallString", "ManifestPath", "InstallDirectory", "DownloadDirectory",
                "WorkshopManifestPath", "WorkshopDirectory",
            ]));
        }

        private SteamInstallation Installation()
        {
            return new SteamInstallation(this.steam.SteamDirectory);
        }
    }
}
