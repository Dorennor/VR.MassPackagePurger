using VR.MassPackagePurger.Integration.Tests.Startup;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Finders;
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
