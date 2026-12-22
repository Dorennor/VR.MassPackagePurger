using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.Chocolatey;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class ChocolateySourceTests
    {
        private const string Program = @"C:\ProgramData\chocolatey\bin\choco.exe";

        private const string List = """
            Chocolatey v2.4.1
            chocolatey 2.4.1
             Title: Chocolatey | Published: 05.11.2026
             Tags: nuget apt-get | Tags: again
             Software Site: https://github.com/chocolatey/choco
             Description: Chocolatey is the package manager.
              Title: not a title, a part of the description
            7zip.install 23.1.0
             Title: 7-Zip (Install) | Published: 01.02.2026
             Documentation: https://docs.example/7zip
             Summary: File archiver
            2 packages installed.
            """;

        [Test]
        public void EveryPackageIsListedAlsoTheLast()
        {
            var apps = Read(List, "2.4.1", "list -nocolor --detail", out _);

            Assert.Multiple(() =>
            {
                Assert.That(apps.Select(app => app.DisplayName), Is.EqualTo((string[])["Chocolatey", "7-Zip (Install)"]));
                Assert.That(apps.Select(app => app.RatingId), Is.EqualTo((string[])["Choco chocolatey", "Choco 7zip.install"]));
                Assert.That(apps[1].DisplayVersion, Is.EqualTo("23.1.0"));
                Assert.That(apps[1].Comment, Is.EqualTo("File archiver"));
                Assert.That(apps[1].UninstallString, Is.EqualTo($"\"{Program}\" uninstall 7zip.install -y -r"));
                Assert.That(apps[1].CleanupCommands.Single().Arguments, Does.Contain("--skipautouninstaller"));
            });
        }

        [Test]
        public void OnlyChocolateyItselfHasItsFolder()
        {
            var apps = Read(List, "2.4.1", "list -nocolor --detail", out _);

            Assert.That(apps.Select(app => app.InstallLocation), Is.EqualTo((string?[])[@"C:\ProgramData\chocolatey", null]));
        }

        [TestCase("1.4.0", "list -lo -nocolor --detail")]
        [TestCase("2.0.0", "list -nocolor --detail")]
        [TestCase("2.5.0-beta-20260101", "list -nocolor --detail")]
        public void OldVersionsAreAskedForLocalPackagesOnly(string version, string arguments)
        {
            Read(string.Empty, version, arguments, out var started);

            Assert.That(started, Is.EqualTo((string[])[Program + "|--version", Program + "|" + arguments]));
        }

        [Test]
        public void NothingWithoutChocolatey()
        {
            Assert.That(new ChocolateySource(new FakeProcessOutput(), () => null).Read(), Is.Empty);
        }

        private static IReadOnlyList<AppEntry> Read(string list, string version, string arguments, out List<string> started)
        {
            var processes = new FakeProcessOutput { Outputs = { ["--version"] = version + "\r\n", [arguments] = list } };
            started = processes.Started;

            return new ChocolateySource(processes, () => Program).Read();
        }
    }
}
