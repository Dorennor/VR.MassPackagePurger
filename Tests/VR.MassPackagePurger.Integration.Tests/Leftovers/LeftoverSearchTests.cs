
using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Integration.Tests.Startup;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class LeftoverSearchTests
    {
        private static IEnumerable<string?> UntouchableFolders =>
        [
            @"C:\", WindowsFolders.WindowsDirectory, WindowsFolders.SystemDirectory, WindowsFolders.ProgramFiles, WindowsFolders.UserProfile,
            WindowsFolders.LocalAppData, WindowsFolders.Downloads, Path.GetDirectoryName(WindowsFolders.UserProfile),
            Path.Combine(WindowsFolders.LocalAppData, "Programs"), Path.Combine(WindowsFolders.UserProfile, "AppData"), AppContext.BaseDirectory,
        ];

        [TestCaseSource(nameof(UntouchableFolders))]
        public void SharedFoldersAreNeverOffered(string folder)
        {
            Assert.That(LeftoverSearch.CleanUp([NewFolder(folder, null)]), Is.Empty);
        }

        [Test]
        public void OwnAutostartEntryIsNeverOffered()
        {
            var entry = new FakeStartupEntry(Path.Combine(AppContext.BaseDirectory, "app.exe"), "Purger");

            Assert.That(LeftoverSearch.CleanUp([new StartupLeftover(entry, null)]), Is.Empty);
        }

        [Test]
        public void ItemFoundTwiceIsOfferedOncePerApp()
        {
            var app = TestApps.Create("Studio");
            var first = NewFolder(@"C:\NotThere\Studio", app);
            var second = NewFolder(@"C:\NOTTHERE\Studio\", app);
            first.Score.Add(Scores.PointsToApp);
            second.Score.Add(Scores.PointsToApp, Scores.ExactName);

            var found = LeftoverSearch.CleanUp([first, second, NewFolder(@"C:\NotThere\Studio", TestApps.Create("Other"))]);

            Assert.Multiple(() =>
            {
                Assert.That(found, Has.Count.EqualTo(2));
                Assert.That(found[0].Score.Total, Is.EqualTo(6));
            });
        }

        [Test]
        public void CleanupCommandIsOfferedByAFullSearch()
        {
            var app = new LeftoverApp
            {
                Name = "Studio 7f3a",
                ProductName = "Studio 7f3a",
                CleanupCommands = [new ProgramCommand("choco.exe", "uninstall studio -n")],
            };
            var search = new LeftoverSearch([new VR.MassPackagePurger.Leftovers.Finders.CleanupCommandFinder()], NullLogger<LeftoverSearch>.Instance);

            var found = search.Find([app], [], [], null, CancellationToken.None);

            Assert.That(found.Single().Location, Is.EqualTo("\"choco.exe\" uninstall studio -n"));
        }

        private static FileSystemLeftover NewFolder(string path, LeftoverApp? app)
        {
            return new(new DirectoryInfo(path), app, LeftoverCategory.Files);
        }
    }
}
