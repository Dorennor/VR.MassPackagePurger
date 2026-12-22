using VR.MassPackagePurger.Common.Text;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    public class TextTests
    {
        [TestCase("Some App 2.4.1", "Some App")]
        [TestCase("Some App v2.4", "Some App")]
        [TestCase("Some App (x64)", "Some App")]
        [TestCase("Some App Helper", "Some App")]
        [TestCase("Some App 2.4 (64-bit) Application", "Some App")]
        [TestCase("7-Zip 23.01 (x64)", "7-Zip")]
        [TestCase("App (x)", "App (x)")]
        [TestCase("2024", "")]
        [TestCase("  ", "")]
        [TestCase(null, "")]
        public void NameWithoutVersion(string? name, string expected)
        {
            Assert.That(NameText.WithoutVersion(name), Is.EqualTo(expected));
        }

        [Test]
        public void EndingsAreCutOffAgainAndAgain()
        {
            Assert.That(NameText.WithoutEndings("Contoso Co., Ltd.", [" Ltd", " Co"], StringComparison.OrdinalIgnoreCase), Is.EqualTo("Contoso"));
        }

        [TestCase("a\uFFFEb\uFDD0c😀", "a?b?c😀")]
        [TestCase("Cafe\u0301", "Caf\u00E9")]
        [TestCase("Contoso", "Contoso")]
        public void NormalizedText(string text, string expected)
        {
            Assert.That(CleanText.Normalize(text), Is.EqualTo(expected));
        }

        [Test]
        public void HalfACharacterIsReplaced()
        {
            var text = string.Concat("a", ((char)0xD800).ToString(), "b");

            Assert.That(CleanText.Normalize(text), Is.EqualTo("a?b"));
        }

        [TestCase("Contoso", "Contoso", 0)]
        [TestCase("Contoso", "Contoso2", 1)]
        [TestCase("Contoso", null, 7)]
        [TestCase(null, null, 0)]
        public void Distance(string? one, string? other, int expected)
        {
            Assert.That(TextDistance.Measure(one, other, 3), Is.EqualTo(expected));
        }

        [TestCase("MsiExec.exe /X{A5DFFAED-47E1-4864-9165-E3DC908646FA}")]
        [TestCase("{A5DFFAED-47E1-4864-9165-E3DC908646FA}_is1")]
        [TestCase("A5DFFAED-47E1-4864-9165-E3DC908646FA")]
        public void GuidInText(string text)
        {
            Assert.Multiple(() =>
            {
                Assert.That(GuidText.TryFind(text, out var id), Is.True);
                Assert.That(id, Is.EqualTo(new Guid("A5DFFAED-47E1-4864-9165-E3DC908646FA")));
            });
        }

        [TestCase(null)]
        [TestCase("Contoso_is1")]
        [TestCase("{Contoso}")]
        public void NoGuidInText(string? text)
        {
            Assert.That(GuidText.TryFind(text, out _), Is.False);
        }
    }
}
