using VR.MassPackagePurger.Integration.Tests.Startup;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Finders.Registry;
using VR.MassPackagePurger.Leftovers.Places;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class LeftoverSearchPlacesTests
    {
        [Test]
        public void FolderAroundTheLastLeftoverIsOfferedToo()
        {
            using var place = new LeftoverTestPlace();
            place.AddFile(@"Data\BulwarkStudios\Ixion\a.txt");
            place.AddFile(@"Data\Others\Ixion\a.txt");
            place.AddFile(@"Data\Others\Something\a.txt");
            var app = TestApps.Create("Ixion", "Bulwark Studios");
            var context = place.CreateContext();

            var around = EmptyFolders.Find(context, [app], [.. new FolderFinder().Prepare(context)(app)]).ToList();

            Assert.That(around.Select(item => item.Location), Is.EqualTo((string[])[Path.Combine(place.Folder, "Data", "BulwarkStudios")]));
        }

        [TestCase("Contoso", null, true)]
        [TestCase("Contoso", "Player", false)]
        [TestCase("Policies", null, false)]
        public void PublisherKeyGoesWithItsLastKey(string publisher, string? otherKey, bool expected)
        {
            using var place = new LeftoverTestPlace();
            place.SetValue($@"{publisher}\Studio", "Language", "en");

            if (otherKey is not null)
                place.SetValue($@"{publisher}\{otherKey}", "Language", "en");

            var app = TestApps.Create("Studio", publisher);
            var context = place.CreateContext();
            var found = new SoftwareKeyFinder([place.Key.Name]).Prepare(context)(app).ToList();

            var around = EmptyKeys.Find(context, [place.Key.Name], [app], found).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(found.Select(item => item.Location), Does.Contain(place.KeyName($@"{publisher}\Studio")));
                Assert.That(around.Select(item => item.Location).Contains(place.KeyName(publisher)), Is.EqualTo(expected));
                Assert.That(around.All(item => item.Score.Confidence >= LeftoverConfidence.Good));
            });
        }

        [TestCase(false, LeftoverConfidence.Good)]
        [TestCase(true, LeftoverConfidence.Questionable)]
        public void EmptyPublisherKeyIsLikelyUnlessThePublisherHasAnotherApp(bool hasOther, LeftoverConfidence expected)
        {
            using var place = new LeftoverTestPlace();
            place.Key.CreateSubKey("Contoso").Dispose();
            var context = place.CreateContext();

            if (hasOther)
                context = place.CreateContext(TestApps.Create("Player"));

            var found = EmptyKeys.Find(context, [place.Key.Name], [TestApps.Create("Studio")], []).Single();

            Assert.That(found.Score.Confidence, Is.EqualTo(expected));
        }

        [TestCase(@"Godot\app_userdata\Studio Game", true)]
        [TestCase(@"RenPy\Studio Game-1528877933", true)]
        [TestCase(@"RenPy\Studio_Game", true)]
        [TestCase(@"Other\Folder\Studio Game", false)]
        [TestCase(@"RenPy\Studio Game 2", false)]
        public void GameInTheFolderOfItsEngineIsLikely(string path, bool expected)
        {
            using var place = new LeftoverTestPlace();
            place.AddFile($@"Data\{path}\save.bin");

            var found = place.Find(new FolderFinder(), TestApps.Create("Studio Game", string.Empty))
                .Single(item => item.Location.EndsWith(path, StringComparison.Ordinal));

            Assert.That(found.Score.Confidence >= LeftoverConfidence.Good, Is.EqualTo(expected));
        }

        [TestCase(false, LeftoverConfidence.Questionable)]
        [TestCase(true, LeftoverConfidence.Bad)]
        public void FolderNamedAsAProgramIsOnlyAHint(bool otherHasItToo, LeftoverConfidence expected)
        {
            using var place = new LeftoverTestPlace();
            place.AddFile(@"Data\XyzDesktop\a.txt");
            place.AddFile(@"Apps\Main\1.0\bin\XyzDesktop.exe");
            var programs = ProgramNames.Read(Path.Combine(place.Folder, "Apps", "Main"));
            var removed = new LeftoverApp { Name = "Studio", ProductName = "Studio", ProgramNames = programs };
            var others = new List<LeftoverApp>();

            if (otherHasItToo)
                others.Add(new() { Name = "Player", ProductName = "Player", ProgramNames = programs });

            var found = place.Find(new FolderFinder(), removed, [.. others]).Single();

            Assert.Multiple(() =>
            {
                Assert.That(found.Location, Does.EndWith("XyzDesktop"));
                Assert.That(found.Score.Confidence, Is.EqualTo(expected));
            });
        }

        [TestCase(@"Programs\EA Desktop\bin", true)]
        [TestCase(@"Programs\Other", false)]
        public void SecondEntryOfAnAppDoesNotKeepItsFolders(string uninstallerFolder, bool expected)
        {
            using var place = new LeftoverTestPlace();
            place.AddFile(@"Data\EADesktop\a.txt");
            place.AddFile(@"Programs\EA Desktop\EADesktop.exe");
            var programs = new HashSet<string> { "eadesktop" };
            var app = new LeftoverApp { Name = "EA app", ProductName = "EA app", InstallLocation = Path.Combine(place.Folder, "Programs", "EA Desktop"), ProgramNames = programs };
            var second = new LeftoverApp { Name = "EA app", ProductName = "EA app", UninstallerLocation = place.AddFolder(uninstallerFolder), ProgramNames = programs };

            var found = place.Find(new FolderFinder(), app, second).Single(item => item.Location.EndsWith("EADesktop", StringComparison.Ordinal));

            Assert.That(found.Score.Confidence >= LeftoverConfidence.Questionable, Is.EqualTo(expected));
        }

        [TestCase("lghub.exe", true)]
        [TestCase("setup.exe", false)]
        public void AppWithoutAFolderIsKnownByItsUninstallersFolder(string program, bool expected)
        {
            using var place = new LeftoverTestPlace();
            place.AddFile(@"Data\LGHUB\settings.db");
            var folder = Path.GetDirectoryName(place.AddFile($@"Programs\LGHUB\{program}"));
            var names = ProgramNames.Read(new LeftoverApp { Name = "Logitech G HUB", ProductName = "Logitech G HUB", UninstallerLocation = folder });
            var app = new LeftoverApp { Name = "Logitech G HUB", ProductName = "Logitech G HUB", Publisher = "Logitech", UninstallerLocation = folder, ProgramNames = names };

            var found = place.Find(new FolderFinder(), app);

            Assert.That(found.Any(item => item.Location.EndsWith(@"Data\LGHUB", StringComparison.Ordinal) && item.Score.Confidence >= LeftoverConfidence.Good), Is.EqualTo(expected));
        }

        [TestCase("Epic Games", LeftoverConfidence.Good)]
        [TestCase("Rockstar Games", LeftoverConfidence.Bad)]
        public void SameShortNameBelongsToThePublisherAroundIt(string publisher, LeftoverConfidence expected)
        {
            using var place = new LeftoverTestPlace();
            place.AddFile($@"Data\{publisher}\Launcher\a.txt");

            var found = place.Find(new FolderFinder(), TestApps.Create("Epic Games Launcher", "Epic Games"), TestApps.Create("Rockstar Games Launcher", "Rockstar Games"))
                .Single(item => item.Location.EndsWith("Launcher", StringComparison.Ordinal));

            Assert.That(found.Score.Confidence, Is.EqualTo(expected));
        }

        [Test]
        public void PublisherKeyWithAValueStays()
        {
            using var place = new LeftoverTestPlace();
            place.SetValue("Contoso", "Shared", "1");

            Assert.That(EmptyKeys.Find(place.CreateContext(), [place.Key.Name], [TestApps.Create("Studio")], []), Is.Empty);
        }

        [Test]
        public void PublisherWithAnotherAppKeepsItsFolder()
        {
            using var place = new LeftoverTestPlace();
            place.AddFolder(@"Data\Contoso");
            var app = TestApps.Create("Studio");
            var context = place.CreateContext(TestApps.Create("Player"));

            var found = EmptyFolders.Find(context, [app], []).Single();

            Assert.That(found.Score.Confidence, Is.LessThan(LeftoverConfidence.Good));
        }

        [Test]
        public void PlaceTheAppNamesIsVerySure()
        {
            using var place = new LeftoverTestPlace();
            var folder = place.AddFolder(@"Data\qwerty-cache");

            Assert.That(FindPlace(place, folder).Score.Confidence, Is.EqualTo(LeftoverConfidence.VeryGood));
        }

        [Test]
        public void PlaceAnotherAppNamesTooIsUnlikely()
        {
            using var place = new LeftoverTestPlace();
            var folder = place.AddFolder(@"Data\qwerty-cache");
            var other = new LeftoverApp { Name = "Other", ProductName = "Other", Places = [new(folder, PlaceSource.App)] };

            var found = FindPlace(place, folder, other);

            Assert.Multiple(() =>
            {
                Assert.That(found.Score.Confidence, Is.EqualTo(LeftoverConfidence.Bad));
                Assert.That(found.Score.Records, Does.Contain(Scores.SharedWithOther with { Detail = "Other" }));
            });
        }

        [Test]
        public void TaskInAFolderIsFoundByItsProgram()
        {
            using var place = new LeftoverTestPlace();
            var folder = place.AddFolder("Studio");
            var tasks = new FakeScheduledTasks();
            tasks.FolderTasks.Add(new("Update", @"\Contoso\Update", GetTaskXml(Path.Combine(folder, "update.exe")), true));
            tasks.FolderTasks.Add(new("Foreign", @"\Contoso\Foreign", GetTaskXml(@"C:\Other\other.exe"), true));

            var found = place.Find(new StartupPathFinder([], tasks), TestApps.Create("Studio", installLocation: folder));

            Assert.That(found.Select(item => item.Location), Is.EqualTo((string[])[@"Task\Contoso\Update"]));
        }

        [Test]
        public void SharedPlaceStaysUnlikelyWhateverElseFits()
        {
            var score = new LeftoverScore();
            score.Add(Scores.NamedByApp, Scores.NamedBySaveList, Scores.PublisherFolder, Scores.ExactName, Scores.SharedWithOther with { Detail = "Other" });

            Assert.That(score.Confidence, Is.EqualTo(LeftoverConfidence.Bad));
        }

        [TestCase(5, 100, true)]
        [TestCase(5, 0.2, false)]
        [TestCase(300, 100, false)]
        [TestCase(-5, 100, false)]
        public void FolderCreatedWithTheAppIsLikelier(int minutesLater, double otherInstalledHoursLater, bool expected)
        {
            using var place = new LeftoverTestPlace();
            var folder = new DirectoryInfo(place.AddFolder("Data"));
            var installedAt = folder.CreationTimeUtc.AddMinutes(-minutesLater);
            var app = new LeftoverApp { Name = "Studio", ProductName = "Studio", InstalledAt = installedAt };
            var other = new LeftoverApp { Name = "Other", ProductName = "Other", InstalledAt = installedAt.AddHours(otherInstalledHoursLater) };
            var item = new FileSystemLeftover(folder, app, LeftoverCategory.Files);

            InstallTimes.Rate(place.CreateContext(other), [item]);

            Assert.That(item.Score.Records.Contains(Scores.CreatedWithApp), Is.EqualTo(expected));
        }

        [Test]
        public void SignerNamesThePublisherWhenTheAppDoesNot()
        {
            using var place = new LeftoverTestPlace();
            place.AddFolder(@"Data\Contoso\Studio");
            var app = new LeftoverApp { Name = "Studio", ProductName = "Studio", Signer = "Contoso" };

            var found = place.Find(new FolderFinder(), app).Single(item => item.Location.EndsWith(@"Contoso\Studio", StringComparison.Ordinal));

            Assert.That(found.Score.Records, Does.Contain(Scores.PublisherFolder));
        }

        private static Leftover FindPlace(LeftoverTestPlace place, string folder, params LeftoverApp[] installed)
        {
            var app = new LeftoverApp { Name = "Studio", ProductName = "Studio", Places = [new(folder, PlaceSource.App)] };

            return place.Find(new AppPlaceFinder(), app, installed).Single();
        }

        private static string GetTaskXml(string program)
        {
            return $"<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Actions><Exec><Command>{program}</Command></Exec></Actions></Task>";
        }
    }
}