using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.Scoop;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class ScoopSourceTests
    {
        private string root = string.Empty;

        private ScoopInstallation scoop = null!;

        [SetUp]
        public void CreateScoop()
        {
            this.root = Directory.CreateTempSubdirectory("MppScoop_").FullName;
            var folder = Path.Combine(this.root, "scoop");
            this.scoop = new ScoopInstallation(folder, Path.Combine(this.root, "global"), Path.Combine(folder, @"shims\scoop.ps1"), @"C:\Windows\powershell.exe");
        }

        [TearDown]
        public void DeleteScoop()
        {
            Directory.Delete(this.root, true);
        }

        [Test]
        public void AppsOfTheJsonList()
        {
            var apps = this.Read("""
                { "buckets": [], "apps": [
                  { "Name": "git", "Version": "2.50.1", "Updated": "2026-01-02T03:04:05+00:00", "Info": "" },
                  { "Name": "vlc", "Version": "3.0", "Updated": { "value": "\/Date(1640995200000)\/", "DateTime": "x" }, "Info": "Global install" } ] }
                """);

            Assert.Multiple(() =>
            {
                Assert.That(apps.Select(app => app.DisplayName), Is.EqualTo((string[])["Scoop", "git", "vlc"]));
                Assert.That(apps[0].ExtraLeftoverFolders, Is.EqualTo((string[])[this.scoop.GlobalFolder]));
                Assert.That(apps[1].InstallDate, Is.EqualTo(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).ToLocalTime()));
                Assert.That(apps[1].UninstallString, Does.EndWith("scoop.ps1\" uninstall git"));
                Assert.That(apps[2].InstallDate, Is.EqualTo(new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToLocalTime()));
                Assert.That(apps[2].UninstallString, Does.EndWith("uninstall vlc --global"));
            });
        }

        [Test]
        public void AppsOfTheOldTextList()
        {
            var apps = this.Read("git (v:2.30.0) [main]\r\nvlc (v:3.0.12) *global* [extras]\r\n");

            Assert.Multiple(() =>
            {
                Assert.That(apps.Skip(1).Select(app => $"{app.DisplayName} {app.DisplayVersion}"), Is.EqualTo((string[])["git 2.30.0", "vlc 3.0.12"]));
                Assert.That(apps[2].UninstallString, Does.EndWith("--global"));
            });
        }

        [Test]
        public void ProgramsAreTakenFromTheManifestOfTheMachine()
        {
            var current = this.AddApp(
                "studio",
                """
                { "homepage": "https://studio.example", "bin": "other.exe",
                  "architecture": { "64bit": { "bin": [["tool.exe", "alias"], "missing.exe", "run.cmd"], "shortcuts": [["studio.exe", "Studio"]] } } }
                """,
                "studio.exe",
                "tool.exe",
                "run.cmd",
                "other.exe");

            var app = this.Read("studio (v:1.0)")[1];

            Assert.Multiple(() =>
            {
                Assert.That(app.InstallLocation, Is.EqualTo(Path.GetDirectoryName(current)));
                Assert.That(app.AboutUrl, Is.EqualTo("https://studio.example"));
                Assert.That(app.SortedExecutables!.Select(Path.GetFileName), Is.EqualTo((string[])["studio.exe", "tool.exe", "run.cmd"]));
            });
        }

        [Test]
        public void ProgramsAreSearchedWhenTheManifestCannotBeRead()
        {
            this.AddApp("studio", "{ broken", "uninstall.exe", "studio.exe");

            Assert.That(this.Read("studio (v:1.0)")[1].SortedExecutables!.Select(Path.GetFileName), Is.EqualTo((string[])["studio.exe", "uninstall.exe"]));
        }

        [Test]
        public void NothingWithoutScoop()
        {
            Assert.That(new ScoopSource(new FakeProcessOutput(), () => null).Read(), Is.Empty);
        }

        private string AddApp(string name, string manifest, params string[] files)
        {
            var current = Directory.CreateDirectory(Path.Combine(this.scoop.Folder, "apps", name, "current")).FullName;
            File.WriteAllText(Path.Combine(current, "manifest.json"), manifest);
            File.WriteAllText(Path.Combine(current, "install.json"), """{ "architecture": "64bit", "bucket": "main" }""");

            foreach (var file in files)
                File.WriteAllText(Path.Combine(current, file), "MZ");

            return current;
        }

        private IReadOnlyList<AppEntry> Read(string export)
        {
            var processes = new FakeProcessOutput { Outputs = { [this.scoop.CreateCommand("export").Arguments] = export } };

            return new ScoopSource(processes, () => this.scoop).Read();
        }
    }
}
