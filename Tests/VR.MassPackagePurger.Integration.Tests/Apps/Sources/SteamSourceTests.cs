using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.Steam;
using VR.MassPackagePurger.Integration.Tests.Helpers.Steam;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class SteamSourceTests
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
        public void GameOfAnotherLibrary()
        {
            var library = this.steam.AddLibrary("Games");
            this.steam.AddApp(library, 440, "Team Game", "team game", 4096);

            var game = this.Read()[0];

            Assert.Multiple(() =>
            {
                Assert.That(game.DisplayName, Is.EqualTo("Team Game"));
                Assert.That(game.RatingId, Is.EqualTo("Steam App 440"));
                Assert.That(game.UninstallerKind, Is.EqualTo(UninstallerType.Steam));
                Assert.That(game.InstallLocation, Is.EqualTo(Path.Combine(library, "common", "team game")));
                Assert.That(game.UninstallString, Does.EndWith("steam://uninstall/440"));
                Assert.That(game.EstimatedSize.GetKbSize(), Is.EqualTo(4));
            });
        }

        [Test]
        public void SteamItselfComesLast()
        {
            this.steam.AddApp(this.steam.MainApps, 440, "Team Game", "team game");
            File.WriteAllText(Path.Combine(this.steam.SteamDirectory, "uninstall.exe"), "MZ");

            var client = this.Read()[^1];

            Assert.Multiple(() =>
            {
                Assert.That(client.DisplayName, Is.EqualTo("Steam"));
                Assert.That(client.InstallLocation, Is.EqualTo(this.steam.SteamDirectory));
                Assert.That(client.IsValid, Is.True);
            });
        }

        [Test]
        public void NothingWithoutSteam()
        {
            Assert.That(new SteamSource(new FakeSteamEnvironment()).Read(), Is.Empty);
        }

        private IReadOnlyList<AppEntry> Read()
        {
            return new SteamSource(new FakeSteamEnvironment { InstallationDirectory = this.steam.SteamDirectory }).Read();
        }
    }
}
