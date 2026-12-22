using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.StoreApps;
using VR.MassPackagePurger.Helpers.StoreApps;
using VR.MassPackagePurger.Integration.Tests.Helpers.StoreApps;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class StoreAppSourceTests
    {
        private const string FullName = "Contoso.Photos_1.0.0.0_x64__abc";

        private string folder = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            this.folder = Directory.CreateTempSubdirectory("MppStoreSource_").FullName;
            File.WriteAllText(
                Path.Combine(this.folder, "AppxManifest.xml"),
                "<Package><Properties><DisplayName>Photo\nStudio</DisplayName><PublisherDisplayName>Contoso</PublisherDisplayName>"
                    + "<Logo>logo.png</Logo></Properties></Package>");
            File.WriteAllText(Path.Combine(this.folder, "logo.png"), "not a picture");
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(this.folder, true);
        }

        [Test]
        public void AppWithABrokenLogoIsStillListed()
        {
            var app = this.Read(this.folder).Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("Photo Studio"));
                Assert.That(app.Comment, Is.EqualTo(FullName));
                Assert.That(app.RatingId, Is.EqualTo("Contoso.Photos"));
                Assert.That(app.QuietUninstallString, Is.EqualTo($"\"C:\\Mpp\\StoreAppHelper.exe\" /uninstall \"{FullName}\""));
                Assert.That(app.UninstallerKind, Is.EqualTo(UninstallerType.StoreApp));
                Assert.That(app.InstallLocation, Is.EqualTo(this.folder));
                Assert.That(app.IconBitmap, Is.Null);
                Assert.That(app.SystemComponent, Is.False);
            });
        }

        [Test]
        public void AppWhoseFolderIsGoneIsNotListed()
        {
            Assert.That(this.Read(Path.Combine(this.folder, "gone")), Is.Empty);
        }

        private IReadOnlyList<AppEntry> Read(string installedPath)
        {
            var catalog = new FakePackageCatalog();
            catalog.Packages.Add(new StorePackage(FullName, "Contoso.Photos", "Photo Studio", "Contoso", installedPath, installedPath, "Folder", false));

            return new StoreAppSource(catalog, new FakeResourceStrings(), new HelperPrograms(@"C:\Mpp"), NullLogger<StoreAppSource>.Instance).Read();
        }
    }
}
