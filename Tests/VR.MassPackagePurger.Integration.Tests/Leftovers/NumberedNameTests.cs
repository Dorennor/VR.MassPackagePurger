using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    public class NumberedNameTests
    {
        [TestCase("Rider2025.3", "Rider", "2025.3")]
        [TestCase("FileZilla 3", "FileZilla", "3")]
        [TestCase("foobar2000-v2", "foobar2000", "2")]
        [TestCase("Firefox", "Firefox", "")]
        [TestCase("2077", "2077", "")]
        [TestCase("", "", "")]
        public void NumberIsSplitOff(string name, string text, string number)
        {
            Assert.That(NumberedName.Split(name), Is.EqualTo(new NumberedName(text, number)));
        }

        [TestCase("4.2", "4.2.1", true)]
        [TestCase("4.2", "4.20", false)]
        [TestCase("4", null, false)]
        public void VersionIsComparedByItsParts(string number, string? version, bool expected)
        {
            Assert.That(NumberedName.IsVersion(number, version), Is.EqualTo(expected));
        }

        [TestCase("Hitman 2", "Hitman", null, "Hitman 2")]
        [TestCase("Blender 4.2.1", "Blender", "4.2.1", "Blender")]
        [TestCase("foobar2000 2.25", "foobar", "2.25", "foobar2000")]
        [TestCase("Office (x64)", "Office", null, "Office")]
        public void NumberOfTheNameStays(string name, string product, string? version, string expected)
        {
            Assert.That(new LeftoverApp { Name = name, ProductName = product, Version = version }.FullName, Is.EqualTo(expected));
        }

        [TestCase("R.E.P.O.", "repo", true)]
        [TestCase("Bulwark Studios", "BulwarkStudios", true)]
        [TestCase("Notepad++", "Notepad", false)]
        [TestCase("...", "", false)]
        public void NamesAreComparedByLettersAndDigits(string one, string other, bool expected)
        {
            Assert.That(NameKey.AreEqual(one, other), Is.EqualTo(expected));
        }
    }
}
