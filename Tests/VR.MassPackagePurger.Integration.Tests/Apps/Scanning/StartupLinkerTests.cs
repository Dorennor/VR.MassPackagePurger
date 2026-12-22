using UninstallTools;

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Apps.Scanning;
using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Integration.Tests.Startup;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Scanning
{
    /// <summary>
    /// "C:\\Apps\\Studio Two" starts with the text "C:\\Apps\\Studio" but is not inside it: BCU gave the neighbour's autostart
    /// entries to the wrong app.
    /// </summary>
    public class StartupLinkerTests
    {
        private string root = string.Empty;

        [SetUp]
        public void SetUp()
        {
            this.root = Path.Combine(Path.GetTempPath(), "MppNeighbours_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(this.root))
                Directory.Delete(this.root, true);
        }

        [Test]
        public void StartupEntryGoesToTheAppWhoseFolderItRunsFrom()
        {
            var studio = this.AddApp("Studio");
            var studioTwo = this.AddApp("Studio Two");
            var entry = new FakeStartupEntry(Path.Combine(studioTwo.InstallLocation!, "app.exe"), "Other");

            StartupLinker.Link([studio, studioTwo], [entry], new ProgramFolders([]));

            Assert.Multiple(() =>
            {
                Assert.That(studio.StartupEntries ?? [], Is.Empty);
                Assert.That(studioTwo.StartupEntries, Is.EquivalentTo((StartupEntry[])[entry]));
            });
        }

        [Test]
        public void NeighbourThatIsNotInTheListGetsNothing()
        {
            var studio = this.AddApp("Studio");
            var entry = new FakeStartupEntry(Path.Combine(this.root, "Studio Two", "app.exe"), "Other");

            StartupLinker.Link([studio], [entry], new ProgramFolders([]));

            Assert.That(studio.StartupEntries ?? [], Is.Empty);
        }

        [Test]
        public void SameProductNameDoesNotTakeTheEntryOfAnotherApp()
        {
            var studio = this.AddApp("Studio");
            var studioTwo = this.AddApp("Studio Two");
            var entry = new FakeStartupEntry(Path.Combine(studioTwo.InstallLocation!, "app.exe"), "Studio");

            StartupLinker.Link([studio, studioTwo], [entry], new ProgramFolders([]));

            Assert.That(studio.StartupEntries ?? [], Is.Empty);
        }

        [Test]
        public void ProductNameStillMatchesOutsideOfAnyApp()
        {
            var studio = this.AddApp("Studio");
            var entry = new FakeStartupEntry(Path.Combine(this.root, "Updater", "update.exe"), "Studio");

            StartupLinker.Link([studio], [entry], new ProgramFolders([]));

            Assert.That(studio.StartupEntries, Is.EquivalentTo((StartupEntry[])[entry]));
        }

        private AppEntry AddApp(string name)
        {
            var folder = Directory.CreateDirectory(Path.Combine(this.root, name)).FullName;

            return new AppEntry { RawDisplayName = name, InstallLocation = folder };
        }
    }
}
