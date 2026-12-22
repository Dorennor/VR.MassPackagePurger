using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Matching;

namespace VR.MassPackagePurger.Integration.Tests.Apps
{
    public class AppMergerTests
    {
        private const string Folder = @"C:\Apps\Studio";

        [Test]
        public void SameAppIsCompletedAndKeepsItsUninstaller()
        {
            var known = new List<AppEntry> { new() { RawDisplayName = "Studio", InstallLocation = Folder, UninstallString = "known.exe", UninstallerKind = UninstallerType.Nsis } };

            AppMerger.Merge(known, [new() { RawDisplayName = "Studio 2026", Publisher = "Contoso", InstallLocation = Folder, UninstallString = "found.exe", UninstallerKind = UninstallerType.InnoSetup }]);

            var app = known.Single();
            Assert.Multiple(() =>
            {
                Assert.That(app.RawDisplayName, Is.EqualTo("Studio 2026"));
                Assert.That(app.Publisher, Is.EqualTo("Contoso"));
                Assert.That(app.UninstallString, Is.EqualTo("known.exe"));
                Assert.That(app.UninstallerKind, Is.EqualTo(UninstallerType.Nsis));
            });
        }

        [Test]
        public void MissingUninstallerIsTakenWithItsKind()
        {
            var known = new List<AppEntry> { new() { RawDisplayName = "Studio", InstallLocation = Folder } };

            AppMerger.Merge(known, [new() { InstallLocation = Folder, UninstallString = "found.exe", UninstallerKind = UninstallerType.InnoSetup }]);

            Assert.Multiple(() =>
            {
                Assert.That(known.Single().UninstallString, Is.EqualTo("found.exe"));
                Assert.That(known.Single().UninstallerKind, Is.EqualTo(UninstallerType.InnoSetup));
            });
        }

        [Test]
        public void WhatOnlyOneSourceKnowsIsAdded()
        {
            var known = new List<AppEntry> { new() { RawDisplayName = "Studio", InstallLocation = Folder } };
            AppEntry[] found = [new() { RawDisplayName = "Photo Editor", InstallLocation = @"C:\Apps\Photos" }, new() { RawDisplayName = "Photo Editor", InstallLocation = @"C:\Apps\Photos" }];

            AppMerger.Merge(known, found);

            Assert.That(known.Select(app => app.DisplayName), Is.EqualTo((string[])["Studio", "Photo Editor", "Photo Editor"]));
        }

        /// <summary>
        /// Otherwise the moved game's folder was listed once more, as an app that can only be deleted.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void FolderThatExistsWins(bool isKnownRight)
        {
            const string gone = @"Q:\Gone\SteamLibrary\steamapps\common\A very long path to a game that was moved to another drive\with more text\and more\and more";
            var folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            string[] locations = [gone, folder];

            if (isKnownRight)
                locations = [folder, gone];

            var known = new List<AppEntry> { new() { RawDisplayName = "Moved Game", RatingId = "Steam App 440", InstallLocation = locations[0] } };

            AppMerger.Merge(known, [new() { RawDisplayName = "Moved Game", RatingId = "Steam App 440", InstallLocation = locations[1] }]);

            Assert.That(known.Single().InstallLocation, Is.EqualTo(folder));
        }

        [Test]
        public void LeftoverHintsOfBothAreKept()
        {
            var known = new List<AppEntry> { new() { InstallLocation = Folder, ExtraLeftoverFolders = { "a" } } };

            AppMerger.Merge(known, [new() { InstallLocation = Folder, ExtraLeftoverFolders = { "b" } }]);

            Assert.That(known.Single().ExtraLeftoverFolders, Is.EqualTo((string[])["a", "b"]));
        }
    }
}
