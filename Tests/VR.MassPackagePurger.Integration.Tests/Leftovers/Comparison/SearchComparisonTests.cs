using VR.MassPackagePurger.Leftovers;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers.Comparison
{
    /// <summary>
    /// The search against that of version 0.2.20 on the same data: places of real apps (Apps.json) and of games from the Ludusavi
    /// manifest (Games.json, half of them next to other games of their publisher). The results of 0.2.20 are kept in the .tsv files.
    /// </summary>
    [TestFixture("Apps")]
    [TestFixture("Games")]
    [Parallelizable(ParallelScope.Self)]
    public class SearchComparisonTests
    {
        private readonly string data;
        private SearchScore old = null!;
        private SearchScore byNames = null!;
        private SearchScore withFiles = null!;
        private SearchScore withSaveList = null!;

        public SearchComparisonTests(string data)
        {
            this.data = data;
        }

        [OneTimeSetUp]
        public void Search()
        {
            var folder = Path.Combine(TestContext.CurrentContext.TestDirectory, "Leftovers", "Comparison");
            var apps = SearchRun.Load(Path.Combine(folder, this.data + ".json"));
            this.old = new(apps, [.. File.ReadLines(Path.Combine(folder, this.data + ".0.2.20.tsv")).Select(ReadItem)]);
            this.byNames = new(apps, SearchRun.Run(apps, false));
            this.withFiles = new(apps, SearchRun.Run(apps, true));
            this.withSaveList = new(apps, SearchRun.Run(apps, true, true));

            foreach (var line in new[] { this.old.Describe("0.2.20"), this.byNames.Describe("now, names only"), this.withFiles.Describe("now, with app files") })
                TestContext.Progress.WriteLine($"{this.data}: {line}");

            TestContext.Progress.WriteLine($"{this.data}: now, with the save list as well: wrongly sure {this.withSaveList.Wrong.Count}");
        }

        [Test]
        public void EverythingFoundBeforeIsStillListed()
        {
            Assert.Multiple(() =>
            {
                Assert.That(this.old.Listed.Except(this.byNames.Listed), Is.Empty);
                Assert.That(this.old.Listed.Except(this.withFiles.Listed), Is.Empty);
            });
        }

        [Test]
        public void LessOfOtherAppsIsRatedSure()
        {
            Assert.Multiple(() =>
            {
                Assert.That(this.byNames.Wrong, Has.Count.LessThan(this.old.Wrong.Count));
                Assert.That(this.withFiles.Wrong, Has.Count.LessThan(this.old.Wrong.Count));
            });
        }

        [Test]
        public void NothingOfAnotherAppIsSureWithTheSaveList()
        {
            Assert.That(this.withSaveList.Wrong, Is.Empty);
        }

        /// <summary>
        /// What was sure before may only drop when another app uses it too.
        /// </summary>
        [Test]
        public void NothingSureBeforeIsLost()
        {
            Assert.That(this.old.Sure.Except(this.withFiles.Sure).Except(this.old.Wrong).Count(), Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void MoreIsFoundForSure()
        {
            Assert.Multiple(() =>
            {
                Assert.That(this.byNames.Sure, Has.Count.GreaterThan(this.old.Sure.Count));
                Assert.That(this.withFiles.Sure, Has.Count.GreaterThan(this.old.Sure.Count));
            });
        }

        private static FoundItem ReadItem(string line)
        {
            var parts = line.Split('\t');

            return new(int.Parse(parts[0]), parts[2], Enum.Parse<LeftoverConfidence>(parts[1]));
        }
    }
}
