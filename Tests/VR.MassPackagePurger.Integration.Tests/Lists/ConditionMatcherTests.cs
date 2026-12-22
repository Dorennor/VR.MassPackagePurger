using UninstallTools;

using VR.MassPackagePurger.Lists.Matching;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Lists;

namespace VR.MassPackagePurger.Integration.Tests.Lists
{
    /// <summary>
    /// One filter condition against one app: comparison methods, target property, inversion, undecidable cases. Uninstall
    /// lists select what gets removed in bulk, so these rules (BCU's) are pinned.
    /// </summary>
    public class ConditionMatcherTests
    {
        [TestCase(SearchComparison.Equals, "contoso photo studio", true)]
        [TestCase(SearchComparison.Equals, "Contoso Photo", false)]
        [TestCase(SearchComparison.Contains, "PHOTO", true)]
        [TestCase(SearchComparison.Contains, "photo studio pro", false)]
        [TestCase(SearchComparison.StartsWith, "contoso", true)]
        [TestCase(SearchComparison.StartsWith, "photo", false)]
        [TestCase(SearchComparison.EndsWith, "STUDIO", true)]
        [TestCase(SearchComparison.EndsWith, "contoso", false)]
        [TestCase(SearchComparison.AnyWord, "nothing studio", true)]
        [TestCase(SearchComparison.AnyWord, "nothing else", false)]
        [TestCase(SearchComparison.Regex, "^Contoso\\s+Photo", true)]
        [TestCase(SearchComparison.Regex, "^contoso", false)]
        public void MethodsOnTheDisplayName(SearchComparison method, string text, bool expected)
        {
            var condition = Condition(text, method, "DisplayName");

            Assert.That(Test(condition), Is.EqualTo(expected));
        }

        [Test]
        public void AllPropertiesMatchesAnyTextProperty()
        {
            var condition = Condition("Fabrikam", SearchComparison.Equals, string.Empty);

            Assert.That(Test(condition), Is.True);
        }

        [Test]
        public void AllPropertiesSkipsYesNoAndEnumProperties()
        {
            // Bool and enum properties (Is64Bit, UninstallerKind...) are only matched when chosen as the target.
            var condition = Condition("False", SearchComparison.Equals, string.Empty);
            var byProperty = Condition("False", SearchComparison.Equals, "IsProtected");

            Assert.Multiple(() =>
            {
                Assert.That(Test(condition), Is.False);
                Assert.That(Test(byProperty), Is.True);
            });
        }

        [Test]
        public void UnknownTargetFallsBackToAllProperties()
        {
            var condition = Condition("Fabrikam", SearchComparison.Equals, "NoSuchProperty");

            Assert.Multiple(() =>
            {
                Assert.That(ListProperty.Find("NoSuchProperty"), Is.Null);
                Assert.That(Test(condition), Is.True);
            });
        }

        [Test]
        public void TargetNameIgnoresCase()
        {
            Assert.That(ListProperty.Find("publisher")?.Id, Is.EqualTo("Publisher"));
        }

        [Test]
        public void EmptyTargetValueCannotBeDecided()
        {
            var condition = Condition("anything", SearchComparison.Contains, "AboutUrl");

            Assert.That(Test(condition), Is.Null);
        }

        [Test]
        public void InvalidRegexCannotBeDecided()
        {
            var condition = Condition("([", SearchComparison.Regex, "DisplayName");

            Assert.That(Test(condition), Is.Null);
        }

        [TestCase("Photo", false)]
        [TestCase("Nothing", true)]
        public void InvertFlipsTheResult(string text, bool expected)
        {
            var condition = Condition(text, SearchComparison.Contains, "DisplayName");
            condition.Invert = true;

            Assert.That(Test(condition), Is.EqualTo(expected));
        }

        [Test]
        public void InvertDoesNotTouchUndecided()
        {
            var condition = Condition("x", SearchComparison.Contains, "AboutUrl");
            condition.Invert = true;

            Assert.That(Test(condition), Is.Null);
        }

        [Test]
        public void EmptyTextCannotBeDecided()
        {
            Assert.That(Test(Condition(string.Empty, SearchComparison.Contains, "DisplayName")), Is.Null);
        }

        [Test]
        public void EndlessPatternCannotBeDecided()
        {
            var condition = Condition("^(([a-z ])+.)+[0-9]$", SearchComparison.Regex, "DisplayName");
            var app = App(new string('a', 60));

            Assert.That(new ConditionMatcher(condition).Test(app), Is.Null);
        }

        [Test]
        public void DisabledCannotBeDecided()
        {
            var condition = Condition("Photo", SearchComparison.Contains, "DisplayName");
            condition.Enabled = false;

            Assert.That(Test(condition), Is.Null);
        }

        internal static ApplicationUninstallerEntry App(string name = "Contoso Photo Studio", string publisher = "Fabrikam")
        {
            return new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                Publisher = publisher,
                DisplayVersion = "2.4.1",
                InstallLocation = @"C:\Program Files\Contoso",
            };
        }

        private static bool? Test(ListCondition condition)
        {
            return new ConditionMatcher(condition).Test(App());
        }

        private static ListCondition Condition(string text, SearchComparison comparison, string targetId)
        {
            return new ListCondition { Text = text, Comparison = comparison, TargetId = targetId };
        }
    }
}
