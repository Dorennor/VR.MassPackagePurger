using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class AppPropertiesReaderTests
    {
        [Test]
        public void EmptyValuesAreLeftOut()
        {
            Assert.Multiple(() =>
            {
                Assert.That(AppPropertiesReader.FormatValue(null), Is.Empty);
                Assert.That(AppPropertiesReader.FormatValue(Guid.Empty), Is.Empty);
                Assert.That(AppPropertiesReader.FormatValue(DateTime.MinValue), Is.Empty);
                Assert.That(AppPropertiesReader.FormatValue(new Version(0, 0)), Is.Empty);
            });
        }

        [Test]
        public void ListsAreJoined()
        {
            Assert.That(AppPropertiesReader.FormatValue(new[] { "a.exe", "b.exe" }), Is.EqualTo("a.exe | b.exe"));
        }

        [Test]
        public void BytesBecomeHex()
        {
            Assert.That(AppPropertiesReader.FormatValue(new byte[] { 0x0A, 0xFF }), Is.EqualTo("0AFF"));
        }

        [Test]
        public void OverviewListsEntryProperties()
        {
            var entry = new AppEntry { DisplayName = "Demo app", Publisher = "Dorennor" };

            var rows = AppPropertiesReader.FromProperties(entry);

            Assert.That(rows.Select(row => row.Value), Does.Contain("Demo app").And.Contain("Dorennor"));
        }
    }
}