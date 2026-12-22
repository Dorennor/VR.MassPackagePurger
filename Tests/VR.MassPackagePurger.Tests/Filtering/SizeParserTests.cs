using VR.MassPackagePurger.Services.Filtering;

namespace VR.MassPackagePurger.Tests.Filtering
{
    public class SizeParserTests
    {
        [TestCase("150", 150L * 1024 * 1024)]
        [TestCase("150 MB", 150L * 1024 * 1024)]
        [TestCase("1,5 GB", 1536L * 1024 * 1024)]
        [TestCase("1.5gb", 1536L * 1024 * 1024)]
        [TestCase("2 ГБ", 2048L * 1024 * 1024)]
        [TestCase("512 KB", 512L * 1024)]
        [TestCase("1 TB", 1024L * 1024 * 1024 * 1024)]
        public void ReadsSizes(string text, long expected)
        {
            var ok = SizeParser.TryParse(text, out var bytes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ok, Is.True);
                Assert.That(bytes, Is.EqualTo(expected));
            }
        }

        [Test]
        public void EmptyMeansNoLimit()
        {
            var ok = SizeParser.TryParse("  ", out var bytes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ok, Is.True);
                Assert.That(bytes, Is.Null);
            }
        }

        [Test]
        public void PlainNumberUsesTheChosenUnit()
        {
            SizeParser.TryParse("3", "GB", out var bytes);

            Assert.That(bytes, Is.EqualTo(3L * 1024 * 1024 * 1024));
        }

        [Test]
        public void SplitsIntoTheBiggestFittingUnit()
        {
            var (number, unit) = SizeParser.Split(1536L * 1024 * 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(double.Parse(number, System.Globalization.CultureInfo.CurrentCulture), Is.EqualTo(1.5));
                Assert.That(unit, Is.EqualTo("GB"));
            }
        }

        [TestCase("abc")]
        [TestCase("10 parsecs")]
        [TestCase("-5 MB")]
        public void RejectsNonsense(string text)
        {
            Assert.That(SizeParser.TryParse(text, out _), Is.False);
        }
    }
}