using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;

using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.Tests.Settings
{
    public partial class TranslationTests
    {
        private static readonly ResourceManager Resources = new("VR.MassPackagePurger.ViewModels.Resources.Strings", typeof(Loc).Assembly);

        private static IEnumerable<string> Codes => AppLanguageInfo.All.Select(info => info.Code).Where(code => code != "en");

        [Test]
        public void EveryLanguageIsOfferedOnce()
        {
            Assert.That(AppLanguageInfo.All.Select(info => info.Language), Is.EquivalentTo(Enum.GetValues<AppLanguage>()));
        }

        [TestCaseSource(nameof(Codes))]
        public void EveryTextIsTranslated(string code)
        {
            var translated = Read(CultureInfo.GetCultureInfo(code));

            Assert.That(translated.Keys, Is.EquivalentTo(Read(CultureInfo.InvariantCulture).Keys));
        }

        /// <summary>
        /// {0} and the like, and the line breaks of the texts that keep them as \n.
        /// </summary>
        [TestCaseSource(nameof(Codes))]
        public void PlaceholdersAreKept(string code)
        {
            var translated = Read(CultureInfo.GetCultureInfo(code));
            var broken = Read(CultureInfo.InvariantCulture)
                .Where(text => translated.TryGetValue(text.Key, out var other) && !GetPlaceholders(text.Value).SequenceEqual(GetPlaceholders(other)))
                .Select(text => text.Key);

            Assert.That(broken, Is.Empty);
        }

        /// <summary>
        /// Every help page has the sections, lists, table rows and links of the English one.
        /// </summary>
        [TestCaseSource(nameof(Codes))]
        public void HelpPageIsComplete(string code)
        {
            Assert.That(GetStructure(code), Is.EqualTo(GetStructure("en")));
        }

        private static IEnumerable<string> GetStructure(string code)
        {
            var page = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Help", $"Help.{code}.html"));

            return [.. HelpElement().Matches(page).Select(match => match.Value)];
        }

        private static IEnumerable<string> GetPlaceholders(string text)
        {
            return Placeholder().Matches(text).Select(match => match.Value).Order(StringComparer.Ordinal);
        }

        private static Dictionary<string, string> Read(CultureInfo culture)
        {
            var texts = Resources.GetResourceSet(culture, true, false);

            if (texts is null)
                return [];

            return texts.Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key, entry => (string?)entry.Value ?? string.Empty);
        }

        [GeneratedRegex(@"\{\d+(?::[^}]*)?\}|\\n")]
        private static partial Regex Placeholder();

        [GeneratedRegex(@"</?(?:h\d|p|ul|ol|li|tr|td|table|nav)\b|<a href=""[^""]*""|\bid=""\w+""")]
        private static partial Regex HelpElement();
    }
}
