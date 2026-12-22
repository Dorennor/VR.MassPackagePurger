using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Steam
{
    /// <summary>
    /// Finding Steam's libraries, on a fake Steam folder.
    /// </summary>
    public class SteamInstallationTests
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
        public void OnlySteamsOwnFolderWithoutLibraries()
        {
            var installation = new SteamInstallation(this.steam.SteamDirectory);

            Assert.Multiple(() =>
            {
                Assert.That(installation.SteamAppsLocations, Has.Count.EqualTo(1));
                Assert.That(installation.SteamAppsLocations[0], Is.EqualTo(this.steam.MainApps).IgnoreCase);
                Assert.That(installation.MainExecutableFilename, Is.EqualTo(Path.Combine(this.steam.SteamDirectory, "Steam.exe")));
            });
        }

        [Test]
        public void LibrariesFromLibraryFoldersVdfOnceEach()
        {
            var games = this.steam.AddLibrary("Games");
            var more = this.steam.AddLibrary("More Games");

            var installation = new SteamInstallation(this.steam.SteamDirectory);

            // Library "0" is Steam's own folder again: it is listed once.
            Assert.That(installation.SteamAppsLocations.Select(path => path.ToUpperInvariant()),
                Is.EqualTo(new[] { this.steam.MainApps, games, more }.Select(path => path.ToUpperInvariant())));
        }

        [Test]
        public void MissingLibraryFoldersAreSkipped()
        {
            var gone = this.steam.AddLibrary("Gone");
            Directory.Delete(Path.GetDirectoryName(gone)!, true);

            var installation = new SteamInstallation(this.steam.SteamDirectory);

            Assert.That(installation.SteamAppsLocations, Has.Count.EqualTo(1));
        }

        [Test]
        public void FindUsesTheEnvironment()
        {
            var installation = SteamInstallation.Find(new FakeSteamEnvironment { InstallationDirectory = this.steam.SteamDirectory });

            Assert.That(installation.InstallationDirectory, Is.EqualTo(this.steam.SteamDirectory));
        }

        [Test]
        public void NoSteamIsAnIoError()
        {
            Assert.Throws<IOException>(() => SteamInstallation.Find(new FakeSteamEnvironment()));
        }
    }
}