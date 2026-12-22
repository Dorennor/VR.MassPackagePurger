using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Lists.Matching;
using VR.MassPackagePurger.Lists.Storage;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.Integration.Tests.Lists
{
    /// <summary>
    /// Filters (all conditions must match) and uninstall lists (excludes win, then any include), plus the list file:
    /// these decide which apps a saved list selects for bulk removal.
    /// </summary>
    public class UninstallListTests
    {
        private string folder = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            this.folder = Path.Combine(Path.GetTempPath(), "MppLists_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.folder);
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(this.folder, true);
        }

        [Test]
        public void FilterNeedsEveryDecidedCondition()
        {
            var both = Filter(false, Condition("Photo", "DisplayName"), Condition("Fabrikam", "Publisher"));
            var oneWrong = Filter(false, Condition("Photo", "DisplayName"), Condition("Northwind", "Publisher"));
            var undecidedIgnored = Filter(false, Condition("Photo", "DisplayName"), Condition("x", "AboutUrl"));

            Assert.Multiple(() =>
            {
                Assert.That(Test(both), Is.True);
                Assert.That(Test(oneWrong), Is.False);
                Assert.That(Test(undecidedIgnored), Is.True);
            });
        }

        [Test]
        public void FilterWithNothingToDecideIsUndecided()
        {
            var disabled = Filter(false, Condition("Photo", "DisplayName"));
            disabled.Enabled = false;

            Assert.Multiple(() =>
            {
                Assert.That(Test(Filter(false)), Is.Null);
                Assert.That(Test(Filter(false, Condition("x", "AboutUrl"))), Is.Null);
                Assert.That(Test(disabled), Is.Null);
            });
        }

        [Test]
        public void ExcludeWinsOverInclude()
        {
            var list = new UninstallListDocument { Filters = [Include("Contoso"), Exclude("Photo")] };

            Assert.That(IsSelected(list, ConditionMatcherTests.App()), Is.False);
        }

        [Test]
        public void AnyIncludeSelects()
        {
            var list = new UninstallListDocument { Filters = [Include("Northwind"), Include("Photo")] };

            Assert.Multiple(() =>
            {
                Assert.That(IsSelected(list, ConditionMatcherTests.App()), Is.True);
                Assert.That(IsSelected(list, ConditionMatcherTests.App("Tailspin Toys")), Is.False);
            });
        }

        [Test]
        public void OnlyExcludesMeanEverythingElseIsSelected()
        {
            var list = new UninstallListDocument { Filters = [Exclude("Photo")] };

            Assert.Multiple(() =>
            {
                Assert.That(IsSelected(list, ConditionMatcherTests.App()), Is.False);
                Assert.That(IsSelected(list, ConditionMatcherTests.App("Tailspin Toys")), Is.True);
            });
        }

        [Test]
        public void EmptyOrDisabledListSelectsNothing()
        {
            Assert.Multiple(() =>
            {
                Assert.That(IsSelected(new UninstallListDocument(), ConditionMatcherTests.App()), Is.False);
                Assert.That(IsSelected(new UninstallListDocument { Enabled = false, Filters = [Exclude("Beta")] }, ConditionMatcherTests.App()), Is.False);
            });
        }

        [Test]
        public void SavedListReadsBackTheSame()
        {
            var path = Path.Combine(this.folder, "list.bcul");
            var list = new UninstallListDocument { Filters = [Include("Photo"), Exclude("Beta")] };
            list.Filters[1].Conditions[0].Invert = true;

            ListFile.Write(list, path);
            var read = ListFile.Read(path);

            Assert.Multiple(() =>
            {
                Assert.That(read.Filters.Select(filter => filter.Exclude), Is.EqualTo((bool[])[false, true]));
                Assert.That(read.Filters[0].Conditions[0].Text, Is.EqualTo("Photo"));
                Assert.That(read.Filters[0].Conditions[0].Comparison, Is.EqualTo(SearchComparison.Contains));
                Assert.That(read.Filters[0].Conditions[0].TargetId, Is.EqualTo("DisplayName"));
                Assert.That(read.Filters[1].Conditions[0].Invert, Is.True);
                // The inverted exclude ("not Beta") hits this app, so the list leaves it out.
                Assert.That(IsSelected(read, ConditionMatcherTests.App()), Is.False);
            });
        }

        [Test]
        public void ListWithLeadingJunkBeforeTheXmlIsStillRead()
        {
            var path = Path.Combine(this.folder, "list.bcul");
            ListFile.Write(new UninstallListDocument { Filters = [Include("Photo")] }, path);
            var text = File.ReadAllText(path);
            File.WriteAllText(path, "\u200B  \r\n" + text);

            Assert.That(ListFile.Read(path).Filters, Has.Count.EqualTo(1));
        }

        [TestCase("", typeof(InvalidDataException))]
        [TestCase("<Other />", typeof(InvalidDataException))]
        [TestCase("<UninstallList><broken", typeof(InvalidDataException))]
        public void BadFilesAreRejected(string contents, Type error)
        {
            var path = Path.Combine(this.folder, "list.bcul");
            File.WriteAllText(path, contents);

            Assert.Throws(error, () => ListFile.Read(path));
        }

        [Test]
        public void DoctypeIsRefused()
        {
            // DTDs are prohibited, so a list file can't pull in external entities.
            var path = Path.Combine(this.folder, "list.bcul");
            File.WriteAllText(path, "<!DOCTYPE UninstallList [<!ENTITY x SYSTEM \"file:///C:/Windows/win.ini\">]><UninstallList>&x;</UninstallList>");

            Assert.Throws<InvalidDataException>(() => ListFile.Read(path));
        }

        /// <summary>
        /// The names and defaults BCU writes; other programs' lists must keep working.
        /// </summary>
        [Test]
        public void ListWrittenByBcuIsRead()
        {
            var path = Path.Combine(this.folder, "bcu.bcul");
            File.WriteAllText(path, """
                <?xml version="1.0"?>
                <UninstallList xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
                  <Filters>
                    <Filter>
                      <Name>Words</Name>
                      <Exclude>false</Exclude>
                      <ComparisonEntries>
                        <FilterCondition>
                          <FilterText>photo beta</FilterText>
                          <TargetPropertyId>displayname</TargetPropertyId>
                        </FilterCondition>
                      </ComparisonEntries>
                      <Enabled>true</Enabled>
                    </Filter>
                  </Filters>
                  <Enabled>false</Enabled>
                </UninstallList>
                """);

            var list = ListFile.Read(path);

            Assert.Multiple(() =>
            {
                Assert.That(list.Enabled, Is.False);
                Assert.That(list.Filters[0].Conditions[0].Comparison, Is.EqualTo(SearchComparison.AnyWord));
                Assert.That(list.Filters[0].Conditions[0].TargetId, Is.EqualTo("DisplayName"));
                Assert.That(IsSelected(list, ConditionMatcherTests.App()), Is.False);
            });
        }

        [Test]
        public void EveryComparisonSurvivesSaving()
        {
            var path = Path.Combine(this.folder, "list.bcul");
            var comparisons = Enum.GetValues<SearchComparison>();
            var conditions = comparisons.Select(comparison => new ListCondition { Text = "x", Comparison = comparison });

            ListFile.Write(new UninstallListDocument { Filters = [new ListFilter { Conditions = [.. conditions] }] }, path);

            Assert.That(ListFile.Read(path).Filters[0].Conditions.Select(condition => condition.Comparison), Is.EqualTo(comparisons));
        }

        private static bool? Test(ListFilter filter)
        {
            return new FilterMatcher(filter).Test(ConditionMatcherTests.App());
        }

        private static bool IsSelected(UninstallListDocument list, AppEntry app)
        {
            return new ListMatcher(list).IsSelected(app);
        }

        private static ListCondition Condition(string text, string target)
        {
            return new ListCondition { Text = text, TargetId = target };
        }

        private static ListFilter Filter(bool exclude, params ListCondition[] conditions)
        {
            return new ListFilter { Name = "f", Exclude = exclude, Conditions = [.. conditions] };
        }

        private static ListFilter Include(string text)
        {
            return Filter(false, Condition(text, "DisplayName"));
        }

        private static ListFilter Exclude(string text)
        {
            return Filter(true, Condition(text, "DisplayName"));
        }
    }
}
