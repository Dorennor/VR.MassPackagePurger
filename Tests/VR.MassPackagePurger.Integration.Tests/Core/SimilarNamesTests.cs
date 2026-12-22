using UninstallTools;
using UninstallTools.Junk.Confidence;
using UninstallTools.Junk.Containers;

namespace VR.MassPackagePurger.Integration.Tests.Core
{
    /// <summary>
    /// The penalty for leftovers that may belong to a similarly named app ("AppX" vs "AppX Extended"): it keeps one app's
    /// removal from taking another app's folders. Only in-memory junk objects, nothing on disk is touched.
    /// </summary>
    public class SimilarNamesTests
    {
        [Test]
        public void FolderNamedAfterAnotherAppIsPenalised()
        {
            var appX = App("AppX");
            var other = App("Contoso Studio");
            var studioFolder = Junk("Contoso Studio", appX);
            var ownFolder = Junk("AppX", appX);

            Test(appX, [appX, other], studioFolder, ownFolder);

            Assert.Multiple(() =>
            {
                Assert.That(studioFolder.Key.Confidence, Does.Contain(ConfidenceRecords.UsedBySimilarNamedApp));
                Assert.That(ownFolder.Key.Confidence, Is.Empty);
            });
        }

        [Test]
        public void AppsWhoseNameContainsThisOneDoNotCount()
        {
            // "AppX Extended" contains "AppX", so its name says nothing against AppX's own folders.
            var appX = App("AppX");
            var folder = Junk("AppX", appX);

            Test(appX, [appX, App("AppX Extended")], folder);

            Assert.That(folder.Key.Confidence, Is.Empty);
        }

        [Test]
        public void ItemNamedAfterAnInstalledLongerNamedAppBelongsToThatApp()
        {
            // One item alone, as the registry scanner passes them.
            var suite = App("Contoso Studio");
            var extended = Junk("Contoso Studio Two", suite);
            var own = Junk("Contoso Studio", suite);

            Test(suite, [suite, App("Contoso Studio Two")], extended);
            Test(suite, [suite, App("Contoso Studio Two")], own);

            Assert.Multiple(() =>
            {
                Assert.That(extended.Key.Confidence, Does.Contain(ConfidenceRecords.ProgramNameIsStillUsed));
                Assert.That(own.Key.Confidence, Is.Empty);
            });
        }

        [Test]
        public void OnlyTheClosestOfSimilarFoldersIsSpared()
        {
            var appX = App("AppX");
            var exact = Junk("AppX", appX);
            var extended = Junk("AppX Extended", appX);
            var tools = Junk("AppX Extended Tools", appX);

            Test(appX, [appX], tools, exact, extended);

            Assert.Multiple(() =>
            {
                Assert.That(exact.Key.Confidence, Is.Empty);
                Assert.That(extended.Key.Confidence, Does.Contain(ConfidenceRecords.UsedBySimilarNamedApp));
                Assert.That(tools.Key.Confidence, Does.Contain(ConfidenceRecords.UsedBySimilarNamedApp));
            });
        }

        [Test]
        public void UnrelatedNamesAreLeftAlone()
        {
            var appX = App("AppX");
            var unrelated = Junk("Settings", appX);
            var own = Junk("AppX", appX);

            Test(appX, [appX, App("Contoso Studio")], unrelated, own);

            Assert.Multiple(() =>
            {
                Assert.That(unrelated.Key.Confidence, Is.Empty);
                Assert.That(own.Key.Confidence, Is.Empty);
            });
        }

        [Test]
        public void PenaltyIsAddedOncePerFolder()
        {
            // Matched both by another app's name and as a non-best similar folder: still one record.
            var appX = App("AppX");
            var exact = Junk("AppX", appX);
            var pro = Junk("AppX Pro", appX);

            Test(appX, [appX, App("Contoso AppX Pro")], exact, pro);

            Assert.That(pro.Key.Confidence.Count(record => record == ConfidenceRecords.UsedBySimilarNamedApp), Is.EqualTo(1));
        }

        private static void Test(ApplicationUninstallerEntry app, ApplicationUninstallerEntry[] all, params KeyValuePair<JunkResultBase, string>[] junk)
        {
            ConfidenceGenerators.TestForSimilarNames(app, all, [.. junk]);
        }

        private static ApplicationUninstallerEntry App(string name)
        {
            return new ApplicationUninstallerEntry { RawDisplayName = name, Publisher = "Contoso" };
        }

        private static KeyValuePair<JunkResultBase, string> Junk(string name, ApplicationUninstallerEntry app)
        {
            // A made-up path: FileSystemJunk only keeps it, nothing reads or deletes it here.
            return new KeyValuePair<JunkResultBase, string>(new FileSystemJunk(new DirectoryInfo(@"C:\NotThere\" + name), app, null), name);
        }
    }
}
