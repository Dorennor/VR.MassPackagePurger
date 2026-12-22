using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    /// <summary>
    /// The penalty for items of a similarly named app keeps the removal of "AppX" from taking the folders of "AppX Extended".
    /// Nothing on the disk is touched: the folders are made up.
    /// </summary>
    public class NameScorerTests
    {
        [Test]
        public void SameNameScores()
        {
            var records = NameScorer.Score(TestApps.Create("Notepad++"), "Notepad++");

            Assert.That(records, Is.EqualTo((ScoreRecord[])[Scores.ExactName, new(2)]));
        }

        [Test]
        public void ForeignNameGivesNothing()
        {
            Assert.That(NameScorer.Score(TestApps.Create("Firefox"), "Discord"), Is.Empty);
        }

        [Test]
        public void DeeperItemsScoreLessUnlessThePublisherIsAbove()
        {
            var app = TestApps.Create("Photo Studio");

            Assert.Multiple(() =>
            {
                Assert.That(GetTotal(NameScorer.Score(app, "Photo Studio", @"C:\Data")), Is.EqualTo(4));
                Assert.That(GetTotal(NameScorer.Score(app, "Photo Studio", @"C:\Data\Stuff", 1)), Is.EqualTo(2));
                Assert.That(GetTotal(NameScorer.Score(app, "Photo Studio", @"C:\Data\Contoso", 1)), Is.EqualTo(6));
            });
        }

        [Test]
        public void ItemNamedAfterAnInstalledAppBelongsToThatApp()
        {
            var suite = TestApps.Create("Contoso Studio");
            var extended = New("Contoso Studio Two", suite);
            var own = New("Contoso Studio", suite);

            Lower(suite, [suite, TestApps.Create("Contoso Studio Two")], extended);
            Lower(suite, [suite, TestApps.Create("Contoso Studio Two")], own);

            Assert.Multiple(() =>
            {
                Assert.That(extended.Score.Records, Does.Contain(Scores.NameStillUsed));
                Assert.That(own.Score.Records, Is.Empty);
            });
        }

        [Test]
        public void ItemThatIsPartOfAnotherAppsNameIsLowered()
        {
            var app = TestApps.Create("AppX");
            var foreign = New("Fabrikam Studio", app);
            var own = New("AppX", app);

            Lower(app, [app, TestApps.Create("Fabrikam Studio")], foreign, own);

            Assert.Multiple(() =>
            {
                Assert.That(foreign.Score.Records, Does.Contain(Scores.SimilarApp));
                Assert.That(own.Score.Records, Is.Empty);
            });
        }

        [Test]
        public void OnlyTheClosestOfSimilarNamesIsSpared()
        {
            var app = TestApps.Create("AppX");
            var tools = New("AppX Extended Tools", app);
            var exact = New("AppX", app);
            var sameName = New("AppX", app);
            var extended = New("AppX Extended", app);

            Lower(app, [app], tools, exact, sameName, extended);

            Assert.Multiple(() =>
            {
                Assert.That(exact.Score.Records, Is.Empty);
                Assert.That(sameName.Score.Records, Is.Empty);
                Assert.That(extended.Score.Records, Is.EqualTo((ScoreRecord[])[Scores.SimilarApp]));
                Assert.That(tools.Score.Records, Is.EqualTo((ScoreRecord[])[Scores.SimilarApp]));
            });
        }

        [TestCase(new[] { -1 }, LeftoverConfidence.Bad)]
        [TestCase(new[] { 0 }, LeftoverConfidence.Questionable)]
        [TestCase(new[] { 1 }, LeftoverConfidence.Questionable)]
        [TestCase(new[] { 4, -2 }, LeftoverConfidence.Good)]
        [TestCase(new[] { 4 }, LeftoverConfidence.Good)]
        // The same reason counts once
        [TestCase(new[] { 4, 4 }, LeftoverConfidence.Good)]
        [TestCase(new[] { 4, 1 }, LeftoverConfidence.VeryGood)]
        [TestCase(new int[0], LeftoverConfidence.Bad)]
        public void ConfidenceFollowsTheSum(int[] changes, LeftoverConfidence expected)
        {
            var score = new LeftoverScore();
            score.Add(changes.Select(change => new ScoreRecord(change)));

            Assert.That(score.Confidence, Is.EqualTo(expected));
        }

        private static int GetTotal(IEnumerable<ScoreRecord> records)
        {
            return records.Sum(record => record.Change);
        }

        private static void Lower(LeftoverApp app, LeftoverApp[] installed, params Leftover[] items)
        {
            NameScorer.LowerSimilarNames(app, installed, [.. items.Select(item => new KeyValuePair<Leftover, string>(item, Path.GetFileName(item.Location)))]);
        }

        private static FileSystemLeftover New(string name, LeftoverApp app)
        {
            return new(new DirectoryInfo(@"C:\NotThere\" + name), app, LeftoverCategory.Files);
        }
    }
}
