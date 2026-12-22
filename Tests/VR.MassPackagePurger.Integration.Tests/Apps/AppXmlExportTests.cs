using System.Xml.Linq;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Export;

namespace VR.MassPackagePurger.Integration.Tests.Apps
{
    /// <summary>
    /// BCU reads this format: element names, invalid XML characters, and that the export doesn't change the apps.
    /// </summary>
    public class AppXmlExportTests
    {
        [Test]
        public void ElementsAreNamedAsInBcu()
        {
            var app = new AppEntry
            {
                DisplayName = "Contoso Studio",
                UninstallString = @"C:\Apps\Studio\unins000.exe",
                UninstallerKind = UninstallerType.InnoSetup,
                RatingId = "Studio",
            };

            var root = XDocument.Parse(AppXmlExport.ToXml([app])).Root!;
            var entry = root.Element("Items")!.Element("ApplicationUninstallerEntry")!;

            Assert.Multiple(() =>
            {
                Assert.That(root.Name.LocalName, Is.EqualTo("ApplicationEntrySerializer"));
                Assert.That(entry.Element("DisplayName")!.Value, Is.EqualTo("Contoso Studio"));
                Assert.That(entry.Element("UninstallerKind")!.Value, Is.EqualTo("InnoSetup"));
                Assert.That(entry.Element("UninstallerLocation")!.Value, Is.EqualTo(@"C:\Apps\Studio"));
                Assert.That(entry.Elements().Select(element => element.Name.LocalName), Is.EqualTo((string[])
                [
                    "DisplayName", "BundleProviderKey", "EstimatedSize", "InstallDate", "Is64Bit", "IsProtected", "IsRegistered", "IsOrphaned", "IsUpdate",
                    "IsValid", "IsWebBrowser", "RatingId", "SystemComponent", "UninstallerFullFilename", "UninstallerKind", "UninstallerLocation",
                    "UninstallString",
                ]));
            });
        }

        [Test]
        public void InvalidCharactersAreLeftOutWithoutTouchingTheApp()
        {
            var app = new AppEntry { DisplayName = "Bad\u0001Name", Publisher = "Contoso" };

            var xml = AppXmlExport.ToXml([app]);

            Assert.Multiple(() =>
            {
                // Checked by character: a culture-aware substring search ignores control characters and always "finds" them.
                Assert.That(xml.Contains('\u0001', StringComparison.Ordinal), Is.False);
                Assert.That(XDocument.Parse(xml).Descendants("DisplayName").Single().Value, Is.EqualTo("BadName"));
                Assert.That(app.DisplayName, Is.EqualTo("Bad\u0001Name"), "the app in the list keeps its value");
            });
        }

        [Test]
        public void NothingToExportIsAnEmptyList()
        {
            Assert.That(XDocument.Parse(AppXmlExport.ToXml([])).Descendants("ApplicationUninstallerEntry"), Is.Empty);
        }
    }
}
