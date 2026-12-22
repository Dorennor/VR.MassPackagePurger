using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class AppSearchTests
    {
        private static readonly DateTime Today = new(2026, 12, 15);

        [TestCase("discord", SearchComparison.Contains, ExpectedResult = true)]
        [TestCase("discord", SearchComparison.Equals, ExpectedResult = true)]
        [TestCase("disc", SearchComparison.Equals, ExpectedResult = false)]
        [TestCase("disc", SearchComparison.StartsWith, ExpectedResult = true)]
        [TestCase("cord", SearchComparison.EndsWith, ExpectedResult = true)]
        [TestCase("steam cord", SearchComparison.AnyWord, ExpectedResult = true)]
        [TestCase("steam epic", SearchComparison.AnyWord, ExpectedResult = false)]
        [TestCase("^dis.*rd$", SearchComparison.Regex, ExpectedResult = true)]
        [TestCase("^cord", SearchComparison.Regex, ExpectedResult = false)]
        public bool ComparesNameByMethod(string text, SearchComparison comparison)
        {
            return new AppSearch(text, comparison, SearchTarget.Name, false).Matches(CreateApp());
        }

        [Test]
        public void TargetLimitsTheSearchedProperty()
        {
            Assert.Multiple(() =>
            {
                Assert.That(Search("Update.exe", SearchTarget.Default).Matches(CreateApp()), Is.False);
                Assert.That(Search("Update.exe", SearchTarget.UninstallCommand).Matches(CreateApp()), Is.True);
                Assert.That(Search("Update.exe", SearchTarget.Everything).Matches(CreateApp()), Is.True);
                Assert.That(Search("Discord Inc", SearchTarget.Name).Matches(CreateApp()), Is.False);
            });
        }

        [Test]
        public void InvertHidesMatchesButNotAnEmptySearch()
        {
            var app = CreateApp();

            Assert.Multiple(() =>
            {
                Assert.That(new AppSearch("discord", SearchComparison.Contains, SearchTarget.Default, true).Matches(app), Is.False);
                Assert.That(new AppSearch("steam", SearchComparison.Contains, SearchTarget.Default, true).Matches(app), Is.True);
                Assert.That(new AppSearch("  ", SearchComparison.Contains, SearchTarget.Default, true).Matches(app), Is.True);
            });
        }

        [Test]
        public void InvalidRegexReportsAnErrorAndHidesNothing()
        {
            var search = new AppSearch("([", SearchComparison.Regex, SearchTarget.Default, false);

            Assert.Multiple(() =>
            {
                Assert.That(search.Error, Is.Not.Null);
                Assert.That(search.Matches(CreateApp()), Is.True);
            });
        }

        [TestCase(ShowOnlyFilter.WebBrowsers, false, ExpectedResult = false)]
        [TestCase(ShowOnlyFilter.WebBrowsers, true, ExpectedResult = true)]
        [TestCase(ShowOnlyFilter.None, false, ExpectedResult = true)]
        public bool ShowOnlyNarrowsTheList(ShowOnlyFilter showOnly, bool isBrowser)
        {
            var app = CreateApp(isWebBrowser: isBrowser);

            return AppFilter.Matches(app, new FilterSettings { ShowOnly = showOnly }, AppSearch.Empty, Today);
        }

        [Test]
        public void ShowOnlyOverridesTheHidingToggle()
        {
            var tweak = CreateApp(isTweak: true);

            Assert.Multiple(() =>
            {
                Assert.That(AppFilter.Matches(tweak, new FilterSettings(), AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(tweak, new FilterSettings { ShowTweaks = true }, AppSearch.Empty, Today), Is.True);
                Assert.That(AppFilter.Matches(tweak, new FilterSettings { ShowOnly = ShowOnlyFilter.Tweaks }, AppSearch.Empty, Today), Is.True);
            });
        }

        [Test]
        public void HideMicrosoftAndInvalidToggles()
        {
            var microsoft = CreateApp(publisher: "Microsoft Corporation");
            var broken = CreateApp(isValid: false);

            Assert.Multiple(() =>
            {
                Assert.That(AppFilter.Matches(microsoft, new FilterSettings { HideMicrosoft = true }, AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(broken, new FilterSettings(), AppSearch.Empty, Today), Is.True);
                Assert.That(AppFilter.Matches(broken, new FilterSettings { ShowInvalid = false }, AppSearch.Empty, Today), Is.False);
            });
        }

        private static AppSearch Search(string text, SearchTarget target)
        {
            return new AppSearch(text, SearchComparison.Contains, target, false);
        }

        private static InstalledApp CreateApp(
            string publisher = "Discord Inc.",
            bool isWebBrowser = false,
            bool isTweak = false,
            bool isValid = true)
        {
            return new(new AppEntry())
            {
                Name = "Discord",
                Publisher = publisher,
                InstallLocation = @"C:\Users\Test\AppData\Local\Discord",
                UninstallString = @"C:\Users\Test\AppData\Local\Discord\Update.exe --uninstall",
                IsWebBrowser = isWebBrowser,
                IsTweak = isTweak,
                IsValid = isValid,
            };
        }
    }
}