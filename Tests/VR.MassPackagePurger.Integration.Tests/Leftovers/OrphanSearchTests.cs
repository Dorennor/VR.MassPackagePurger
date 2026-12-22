using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Orphans;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class OrphanSearchTests
    {
        [TestCase("NVIDIA Corporation", true)]
        [TestCase(".minecraft", true)]
        [TestCase("discord", true)]
        [TestCase("JetBrains", true)]
        [TestCase("ab", true)]
        [TestCase("Some Removed Tool", false)]
        public void NameIndexMatchesBothWays(string folder, bool used)
        {
            var index = new AppNameIndex(["NVIDIA", "Minecraft Launcher", "Discord", "JetBrains Rider 2025.3", null]);

            Assert.That(index.IsUsed(folder), Is.EqualTo(used));
        }

        // GOG Galaxy names its publisher "GOG.com", its folder something else
        [TestCase("GOG Sp. z o.o", "GOG GALAXY", "GOG GALAXY")]
        [TestCase("GOG Sp. z o.o", "Something else", null)]
        [TestCase("Some folder", "Named place", "Studio")]
        [TestCase("Another folder", "Calculator", null)]
        public void FolderWithAnInstalledAppInsideIsUnlikely(string folder, string child, string? expectedOwner)
        {
            using var place = new LeftoverTestPlace();
            place.AddFile($@"Data\{folder}\{child}\a.txt");
            var galaxy = TestApps.Create("GOG GALAXY", "GOG.com");
            var studio = new LeftoverApp { Name = "Studio", ProductName = "Studio", Places = [new(Path.Combine(place.Folder, "Data", "Some folder", "Named place"), PlaceSource.App)] };
            var store = new LeftoverApp { Name = "Calculator", ProductName = "Calculator", Installer = InstallerKind.StoreApp };

            var found = Scan(place, galaxy, studio, store);

            Assert.Multiple(() =>
            {
                Assert.That(found.Score.Confidence == LeftoverConfidence.Bad, Is.EqualTo(expectedOwner is not null || found.Score.Records.Any(record => record.Reason == ScoreReason.ChangedRecently)));
                Assert.That(found.Score.Records.FirstOrDefault(record => record.Reason == ScoreReason.BelongsToOther)?.Detail, Is.EqualTo(expectedOwner));
            });
        }

        [Test]
        public void FolderNamedAsAProgramBelongsToItsApp()
        {
            using var place = new LeftoverTestPlace();
            place.AddFile(@"Data\XyzDesktop\a.txt");
            var app = new LeftoverApp { Name = "Studio", ProductName = "Studio", ProgramNames = new HashSet<string> { "xyzdesktop" } };

            Assert.That(Scan(place, app).Score.Records.Single(record => record.Reason == ScoreReason.BelongsToOther).Detail, Is.EqualTo("Studio"));
        }

        [Test]
        public void EmptyFolderStaysLikelyWhoeverItBelongsTo()
        {
            using var place = new LeftoverTestPlace();
            place.AddFolder(@"Data\GOG Sp. z o.o\GOG GALAXY");

            Assert.That(Scan(place, TestApps.Create("GOG GALAXY", "GOG.com")).Score.Confidence, Is.GreaterThanOrEqualTo(LeftoverConfidence.Good));
        }

        private static Leftover Scan(LeftoverTestPlace place, params LeftoverApp[] installed)
        {
            var results = new List<Leftover>();
            new OrphanFolderScanner(place.CreateContext(installed), CancellationToken.None)
                .ScanFolder(results, LeftoverCategory.AppDataLocal, Path.Combine(place.Folder, "Data"), false);

            return results.Single();
        }

        [Test]
        public void ParsesLibraryFolders()
        {
            const string vdf = """
                "libraryfolders"
                {
                    "0"
                    {
                        "path"		"C:\\Program Files (x86)\\Steam"
                        "apps" { "228980" "0" }
                    }
                    "1"
                    {
                        "path"		"D:\\SteamLibrary"
                    }
                }
                """;

            Assert.That(SteamLibraryReader.ParseLibraryFolders(vdf), Is.EqualTo((string[])[@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary"]));
        }

        [Test]
        public void ParsesManifest()
        {
            const string acf = """
                "AppState"
                {
                    "appid"		"570940"
                    "name"		"DARK SOULS: REMASTERED"
                    "installdir"		"DARK SOULS REMASTERED"
                }
                """;

            Assert.That(SteamLibraryReader.ParseManifest(acf), Is.EqualTo(("570940", "DARK SOULS REMASTERED")));
        }
    }
}