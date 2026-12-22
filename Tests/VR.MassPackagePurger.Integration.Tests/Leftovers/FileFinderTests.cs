using VR.MassPackagePurger.Integration.Tests.Native;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Orphans;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class FileFinderTests
    {
        private LeftoverTestPlace place;

        [SetUp]
        public void SetUp()
        {
            this.place = new();
        }

        [TearDown]
        public void TearDown()
        {
            this.place.Dispose();
        }

        [Test]
        public void FoldersNamedAfterTheAppAreFoundThreeLevelsDeep()
        {
            this.place.AddFile(@"Data\Contoso\Photo Studio\settings.ini");
            this.place.AddFile(@"Data\Contoso\Other\settings.ini");
            this.place.AddFile(@"Data\A\B\Photo Studio\settings.ini");
            this.place.AddFile(@"Data\A\B\C\Photo Studio\settings.ini");

            var found = this.place.Find(new FolderFinder(), TestApps.Create("Photo Studio"));

            // On level 3 "2 - 2*2" and the exact name leave 0: found, but only as unsure
            Assert.Multiple(() =>
            {
                Assert.That(this.GetNames(found), Is.EquivalentTo((string[])[@"Data\Contoso\Photo Studio", @"Data\A\B\Photo Studio"]));
                Assert.That(found.Single(item => item.Location.Contains("Contoso")).Score.Confidence, Is.EqualTo(LeftoverConfidence.VeryGood));
                Assert.That(found.Single(item => !item.Location.Contains("Contoso")).Score.Confidence, Is.EqualTo(LeftoverConfidence.Questionable));
            });
        }

        [Test]
        public void FolderWithAnotherInstalledAppIsUnlikely()
        {
            var other = TestApps.Create("Plugins", installLocation: this.place.AddFolder(@"Program Files\Photo Studio\Plugins"));
            var found = this.place.Find(new FolderFinder(), TestApps.Create("Photo Studio"), other);

            Assert.That(found.Single().Score.Confidence, Is.EqualTo(LeftoverConfidence.Bad));
        }

        [Test]
        public void NeighbourWithALongerNameIsNotUsingTheFolder()
        {
            var studio = this.place.AddFolder(@"Program Files\Studio");
            var neighbour = TestApps.Create("Studio Two", installLocation: this.place.AddFolder(@"Program Files\Studio Two"));
            var nested = TestApps.Create("Plugins", installLocation: this.place.AddFolder(@"Program Files\Studio\Plugins"));

            Assert.Multiple(() =>
            {
                Assert.That(this.place.CreateContext(neighbour).IsFolderUsed(studio, null), Is.False);
                Assert.That(this.place.CreateContext(neighbour, nested).IsFolderUsed(studio, null), Is.True);
                Assert.That(this.place.CreateContext(neighbour, nested).IsFolderUsed(studio, nested), Is.False);
            });
        }

        [Test]
        public void ParentThatOnlyHoldsLeftoversScoresHigher()
        {
            this.place.AddFolder(@"Data\Photo Studio\Photo Studio");
            this.place.AddFile(@"Program Files\Photo Studio\readme.txt");

            var found = this.place.Find(new FolderFinder(), TestApps.Create("Photo Studio"));

            Assert.Multiple(() =>
            {
                Assert.That(this.Get(found, @"Data\Photo Studio").Score.Records, Does.Contain(Scores.AllSubfoldersMatched));
                Assert.That(this.Get(found, @"Program Files\Photo Studio").Score.Records, Does.Not.Contain(Scores.AllSubfoldersMatched));
            });
        }

        [Test]
        public void InstallFolderAndUninstallerAreFound()
        {
            var uninstaller = this.place.AddFile(@"Apps\Studio\unins000.exe");
            var app = new LeftoverApp
            {
                Name = "Studio",
                ProductName = "Studio",
                InstallLocation = Path.GetDirectoryName(uninstaller),
                UninstallerFile = uninstaller,
                Installer = InstallerKind.SingleFile,
                ExtraFolders = [this.place.AddFolder("Global"), Path.Combine(this.place.Folder, "Gone")],
            };

            var found = this.place.Find(new InstallLocationFinder(), app, app);

            Assert.Multiple(() =>
            {
                Assert.That(this.GetNames(found), Is.EqualTo((string[])[@"Apps\Studio", @"Apps\Studio\unins000.exe", "Global"]));
                Assert.That(found.Select(item => item.Score.Total), Is.EqualTo((int[])[4, 4, 8]));
            });
        }

        [Test]
        public void PrefetchFileOfANameOthersUseIsNotSure()
        {
            this.place.AddFile("Prefetch\\STUDIO.EXE-1A2B3C4D.pf");
            this.place.AddFile("Prefetch\\UNINS000.EXE-1A2B3C4D.pf");
            this.place.AddFile("Prefetch\\OTHER.EXE-1A2B3C4D.pf");
            var app = TestApps.Create("Studio", programs: [@"C:\Apps\Studio\studio.exe", @"C:\Apps\Studio\unins000.exe"]);
            var other = TestApps.Create("Other", programs: [@"C:\Apps\Other\unins000.exe"]);

            var found = this.place.Find(new PrefetchFinder(Path.Combine(this.place.Folder, "Prefetch")), app, app, other);

            Assert.That(found.Select(item => (Path.GetFileName(item.Location), item.Score.Total)),
                Is.EquivalentTo(((string, int)[])[("STUDIO.EXE-1A2B3C4D.pf", 4), ("UNINS000.EXE-1A2B3C4D.pf", 0)]));
        }

        [Test]
        public void ErrorReportsMayCarryAShortenedName()
        {
            this.place.AddFolder(@"Reports\AppCrash_contosophotostu_1234_5678");
            this.place.AddFolder(@"Reports\AppCrash_other.exe_1234_5678");
            this.place.AddFolder(@"Reports\AppCrash_c_1234_5678");
            var app = TestApps.Create("Studio", programs: [@"C:\Apps\Studio\ContosoPhotoStudio.exe"]);

            var found = this.place.Find(new ErrorReportFinder([Path.Combine(this.place.Folder, "Reports"), @"C:\NotThere"]), app);

            Assert.That(this.GetNames(found), Is.EqualTo((string[])[@"Reports\AppCrash_contosophotostu_1234_5678"]));
        }

        [Test]
        public void ShortcutsIntoTheAppsFolderAreFound()
        {
            var links = this.place.AddFolder("Links");
            var program = this.place.AddFile(@"Apps\Studio\studio.exe");
            TestShortcut.Create(Path.Combine(links, "Start me.lnk"), program);
            TestShortcut.Create(Path.Combine(links, "Neighbour.lnk"), this.place.AddFile(@"Apps\Studio Two\studio.exe"));
            var app = TestApps.Create("Studio", installLocation: Path.GetDirectoryName(program));
            var twin = TestApps.Create("Studio Addon", installLocation: Path.GetDirectoryName(program));
            var finder = new ShortcutFinder([new(links, SearchOption.AllDirectories)]);

            Assert.Multiple(() =>
            {
                Assert.That(this.GetNames(this.place.Find(finder, app, app)), Is.EqualTo((string[])[@"Links\Start me.lnk"]));
                Assert.That(this.place.Find(finder, app, app).Single().Score.Confidence, Is.EqualTo(LeftoverConfidence.Good));
                Assert.That(this.place.Find(finder, app, app, twin).Single().Score.Confidence, Is.EqualTo(LeftoverConfidence.Bad));
            });
        }

        [Test]
        public void SteamCachesAreFoundAfterTheGameIsGone()
        {
            this.place.AddFolder(@"Library\steamapps\common");
            this.place.AddFolder(@"Library\steamapps\shadercache\570");
            this.place.AddFolder(@"Library\steamapps\downloading\1570");
            var game = new LeftoverApp
            {
                Name = "Game",
                ProductName = "Game",
                Installer = InstallerKind.Steam,
                SteamAppId = "570",
                InstallLocation = Path.Combine(this.place.Folder, @"Library\steamapps\common\Game"),
            };

            Assert.That(this.GetNames(this.place.Find(new SteamCacheFinder(), game)), Is.EqualTo((string[])[@"Library\steamapps\shadercache\570"]));
        }

        [Test]
        public void ProgramFoldersWithoutAnAppAreOrphans()
        {
            this.place.AddFolder(@"Program Files\Empty");
            this.place.AddFile(@"Program Files\Removed Tool\readme.txt");
            this.place.AddFile(@"Program Files\Fabrikam\Used\used.exe");
            this.place.AddFile(@"Program Files\Fabrikam\Old\readme.txt");
            var used = TestApps.Create("Used App", installLocation: Path.Combine(this.place.Folder, @"Program Files\Fabrikam\Used"));

            var found = new ProgramFolderScanner(this.place.CreateContext(used), CancellationToken.None).Find().ToList();

            Assert.Multiple(() =>
            {
                Assert.That(this.Get(found, @"Program Files\Empty").Score.Confidence, Is.EqualTo(LeftoverConfidence.VeryGood));
                Assert.That(this.Get(found, @"Program Files\Removed Tool").Score.Confidence, Is.EqualTo(LeftoverConfidence.Good));
                Assert.That(this.Get(found, @"Program Files\Fabrikam\Old").Score.Confidence, Is.EqualTo(LeftoverConfidence.Questionable));
                Assert.That(this.Get(found, @"Program Files\Fabrikam").Score.Confidence, Is.EqualTo(LeftoverConfidence.Bad));
                Assert.That(this.GetNames(found), Does.Not.Contain(@"Program Files\Fabrikam\Used"));
            });
        }

        private IEnumerable<string> GetNames(IEnumerable<Leftover> found)
        {
            return found.Select(item => Path.GetRelativePath(this.place.Folder, item.Location));
        }

        private Leftover Get(IEnumerable<Leftover> found, string name)
        {
            return found.Single(item => item.Location == Path.Combine(this.place.Folder, name));
        }
    }
}
