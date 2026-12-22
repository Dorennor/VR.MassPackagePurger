using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Junk.Finders;

using VR.MassPackagePurger.Integration.Tests.Startup;
using VR.MassPackagePurger.Startup;

namespace VR.MassPackagePurger.Integration.Tests.Core
{
    /// <summary>
    /// "C:\\Apps\\Studio Two" starts with the text "C:\\Apps\\Studio" but is not inside it: BCU gave the neighbour's autostart
    /// entries to the wrong app.
    /// </summary>
    public class NeighbourFoldersTests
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
            var entry = new FakeStartupEntry(Path.Combine(studioTwo.InstallLocation, "app.exe"), "Other");

            ApplicationUninstallerFactory.AttachStartupEntries([studio, studioTwo], [entry]);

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

            ApplicationUninstallerFactory.AttachStartupEntries([studio], [entry]);

            Assert.That(studio.StartupEntries ?? [], Is.Empty);
        }

        [Test]
        public void SameProductNameDoesNotTakeTheEntryOfAnotherApp()
        {
            var studio = this.AddApp("Studio");
            var studioTwo = this.AddApp("Studio Two");
            var entry = new FakeStartupEntry(Path.Combine(studioTwo.InstallLocation, "app.exe"), "Studio");

            ApplicationUninstallerFactory.AttachStartupEntries([studio, studioTwo], [entry]);

            Assert.That(studio.StartupEntries ?? [], Is.Empty);
        }

        [Test]
        public void ProductNameStillMatchesOutsideOfAnyApp()
        {
            var studio = this.AddApp("Studio");
            var entry = new FakeStartupEntry(Path.Combine(this.root, "Updater", "update.exe"), "Studio");

            ApplicationUninstallerFactory.AttachStartupEntries([studio], [entry]);

            Assert.That(studio.StartupEntries, Is.EquivalentTo((StartupEntry[])[entry]));
        }

        [TestCase(@"C:\Apps\Studio Two", false)]
        [TestCase(@"C:\Apps\Studio", true)]
        [TestCase(@"c:\apps\studio\", true)]
        [TestCase(@"C:\Apps\Studio\Plugins", true)]
        public void FolderIsUsedOnlyByAppsInsideIt(string otherLocation, bool expected)
        {
            Assert.That(JunkCreatorBase.CheckIfDirIsStillUsed(@"C:\Apps\Studio", [otherLocation]), Is.EqualTo(expected));
        }

        private ApplicationUninstallerEntry AddApp(string name)
        {
            var folder = Directory.CreateDirectory(Path.Combine(this.root, name)).FullName;

            return new ApplicationUninstallerEntry { RawDisplayName = name, InstallLocation = folder };
        }
    }
}
