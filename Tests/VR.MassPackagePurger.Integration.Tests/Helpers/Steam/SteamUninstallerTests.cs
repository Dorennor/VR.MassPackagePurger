using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Steam
{
    /// <summary>
    /// Uninstalling a Steam app on a fake library with a fake environment: quiet deletes exactly that app's files, loud
    /// hands over to Steam and waits. No real Steam is closed or started.
    /// </summary>
    public class SteamUninstallerTests
    {
        private static readonly TimeSpan NoWait = TimeSpan.FromMilliseconds(1);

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
        public void QuietDeletesTheAppsFilesOnly()
        {
            this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2");
            SteamLibraryFixture.AddFolder(this.steam.MainApps, "downloading", "440");
            SteamLibraryFixture.AddFolder(this.steam.MainApps, "workshop", "content", "440");
            File.WriteAllText(Path.Combine(this.steam.MainApps, "workshop", "appworkshop_440.acf"), "x");
            var other = this.steam.AddApp(this.steam.MainApps, 570, "Dota 2", "dota 2 beta");
            var otherDownload = SteamLibraryFixture.AddFolder(this.steam.MainApps, "downloading", "570");
            var otherWorkshop = SteamLibraryFixture.AddFolder(this.steam.MainApps, "workshop", "content", "570");
            var app = SteamApps.FromAppId(new SteamInstallation(this.steam.SteamDirectory), 440);
            var environment = new FakeSteamEnvironment { SteamRunning = true };
            using var output = new StringWriter();

            new SteamUninstaller(environment, output, NoWait).Uninstall(app, true, () => false);

            Assert.Multiple(() =>
            {
                Assert.That(environment.CloseCalls, Is.EqualTo(1));
                Assert.That(environment.Started, Is.Empty);
                Assert.That(File.Exists(app.ManifestPath), Is.False);
                Assert.That(Directory.Exists(app.InstallDirectory), Is.False);
                Assert.That(Directory.Exists(app.DownloadDirectory), Is.False);
                Assert.That(Directory.Exists(app.WorkshopDirectory), Is.False);
                Assert.That(File.Exists(app.WorkshopManifestPath), Is.False);
                Assert.That(File.Exists(other), Is.True);
                Assert.That(Directory.Exists(Path.Combine(this.steam.MainApps, "common", "dota 2 beta")), Is.True);
                Assert.That(Directory.Exists(otherDownload), Is.True);
                Assert.That(Directory.Exists(otherWorkshop), Is.True);
                Assert.That(output.ToString(), Does.StartWith("Uninstalling SteamApp with ID 440 silently"));
                Assert.That(output.ToString(), Does.Contain("Killing Steam processes"));
            });
        }

        [Test]
        public void QuietWithoutRunningSteamSaysNothingAboutIt()
        {
            this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2");
            var app = SteamApps.FromAppId(new SteamInstallation(this.steam.SteamDirectory), 440);
            using var output = new StringWriter();

            new SteamUninstaller(new FakeSteamEnvironment(), output, NoWait).Uninstall(app, true, () => false);

            Assert.That(output.ToString(), Does.Not.Contain("Killing"));
        }

        [Test]
        public void LoudStartsSteamsUninstallAndWaitsForTheManifest()
        {
            var manifest = this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2");
            var app = SteamApps.FromAppId(new SteamInstallation(this.steam.SteamDirectory), 440);
            var environment = new FakeSteamEnvironment { OnStart = () => File.Delete(manifest) };
            using var output = new StringWriter();

            new SteamUninstaller(environment, output, NoWait).Uninstall(app, false, () => false);

            Assert.Multiple(() =>
            {
                Assert.That(environment.Started, Is.EqualTo((SplitCommand[])
                [
                    new SplitCommand(Path.Combine(this.steam.SteamDirectory, "Steam.exe"), "steam://uninstall/440"),
                ]));
                Assert.That(environment.CloseCalls, Is.Zero);
                Assert.That(Directory.Exists(app.InstallDirectory), Is.True, "loud mode leaves the deleting to Steam");
            });
        }

        [Test]
        public void LoudWaitCanBeCancelled()
        {
            this.steam.AddApp(this.steam.MainApps, 440, "Team Fortress 2", "Team Fortress 2");
            var app = SteamApps.FromAppId(new SteamInstallation(this.steam.SteamDirectory), 440);
            var asked = 0;
            using var output = new StringWriter();

            Assert.Throws<OperationCanceledException>(() =>
                new SteamUninstaller(new FakeSteamEnvironment(), output, NoWait).Uninstall(app, false, () => ++asked >= 3));
            Assert.That(asked, Is.EqualTo(3));
        }
    }
}