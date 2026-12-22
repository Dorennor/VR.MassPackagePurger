using VR.MassPackagePurger.Startup.Matching;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    public class StartupMatcherTests
    {
        private static readonly StartupOwner Studio = new("Studio", @"C:\Apps\Studio", null);
        private static readonly StartupOwner StudioTwo = new("Studio Two", @"C:\Apps\Studio Two", null);

        [Test]
        public void EntryGoesToTheAppWhoseFolderItRunsFrom()
        {
            Assert.That(Match(@"C:\Apps\Studio Two\app.exe", "Other", Studio, StudioTwo), Is.EqualTo((bool[])[false, true]));
        }

        [Test]
        public void DeeperFolderWins()
        {
            var plugin = new StartupOwner("Plugin", @"C:\Apps\Studio\Plugin", null);

            Assert.That(Match(@"C:\Apps\Studio\Plugin\p.exe", "Other", Studio, plugin), Is.EqualTo((bool[])[false, true]));
        }

        [Test]
        public void AppsSharingAFolderAllGetTheEntry()
        {
            var edition = new StartupOwner("Studio Pro", @"c:\apps\studio", null);

            Assert.That(Match(@"C:\Apps\Studio\app.exe", "Other", Studio, edition), Is.EqualTo((bool[])[true, true]));
        }

        [Test]
        public void UninstallerFolderCountsToo()
        {
            var owner = new StartupOwner("Tool", null, @"C:\Uninstallers\Tool");

            Assert.That(Match(@"C:\Uninstallers\Tool\update.exe", "Other", owner), Is.EqualTo((bool[])[true]));
        }

        [Test]
        public void SameProductNameDoesNotTakeTheEntryOfAnotherApp()
        {
            Assert.That(Match(@"C:\Apps\Studio Two\app.exe", "Studio", Studio, StudioTwo), Is.EqualTo((bool[])[false, true]));
        }

        [TestCase(@"C:\Updater\update.exe")]
        [TestCase(null)]
        public void ProductNameMatchesOutsideOfAnyApp(string? file)
        {
            Assert.That(Match(file, "studio", Studio, StudioTwo), Is.EqualTo((bool[])[true, false]));
        }

        [Test]
        public void MissingNamesDoNotMatchEachOther()
        {
            Assert.That(Match(@"C:\Updater\update.exe", string.Empty, new StartupOwner(string.Empty, null, null)), Is.EqualTo((bool[])[false]));
        }

        private static bool[] Match(string? file, string productName, params StartupOwner[] owners)
        {
            return [.. StartupMatcher.Match(owners, [new FakeStartupEntry(file, productName)]).Select(entries => entries.Count == 1)];
        }
    }
}
