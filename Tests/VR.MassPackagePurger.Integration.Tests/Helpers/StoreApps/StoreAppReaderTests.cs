using VR.MassPackagePurger.Helpers.StoreApps;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.StoreApps
{
    /// <summary>
    /// Building the Store app list from fake packages whose folders (AppxManifest.xml, logos) are in a temp folder.
    /// </summary>
    public class StoreAppReaderTests
    {
        private const string PackageName = "Contoso.PhotoStudio";

        private string root = string.Empty;

        private FakePackageCatalog catalog = null!;

        private FakeResourceStrings resources = null!;

        private List<Exception> errors = null!;

        [SetUp]
        public void CreateFolder()
        {
            this.root = Path.Combine(Path.GetTempPath(), "MppStore_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.root);
            this.catalog = new FakePackageCatalog();
            this.resources = new FakeResourceStrings();
            this.errors = [];
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(this.root, true);
        }

        [Test]
        public void PlainNamesAndLogoFromTheManifest()
        {
            var folder = this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png");
            this.AddFile(folder, @"Assets\Logo.png");

            var app = this.ReadSingle();

            Assert.Multiple(() =>
            {
                Assert.That(app.FullName, Is.EqualTo(PackageName + "_1.0.0.0_x64__abc"));
                Assert.That(app.DisplayName, Is.EqualTo("Photo Studio"));
                Assert.That(app.PublisherDisplayName, Is.EqualTo("Contoso Ltd"));
                Assert.That(app.Logo, Is.EqualTo(Path.Combine(folder, @"Assets\Logo.png")));
                Assert.That(app.InstalledLocation, Is.EqualTo(folder));
                Assert.That(app.IsProtected, Is.False);
                Assert.That(this.resources.Lookups, Is.Empty);
            });
        }

        [Test]
        public void ResourceNameIsResolvedFromResourcesPri()
        {
            var folder = this.AddPackage("ms-resource:AppName", "Contoso Ltd", @"Assets\Logo.png");
            this.resources.Values[Path.Combine(folder, "resources.pri") + $"|ms-resource://{PackageName}/resources/AppName"] = "  Resolved Name ";

            Assert.That(this.ReadSingle().DisplayName, Is.EqualTo("Resolved Name"));
        }

        [Test]
        public void ResourceNameTriesThreeKeyForms()
        {
            // ms-resource:Strings/AppName: the last segment under "resources", then the segments after the first one, then as is.
            var folder = this.AddPackage("ms-resource:Strings/AppName", "Contoso Ltd", @"Assets\Logo.png");
            var pri = Path.Combine(folder, "resources.pri");

            this.ReadSingle();

            Assert.That(this.resources.Lookups.Take(3), Is.EqualTo((string[])
            [
                pri + $"|ms-resource://{PackageName}/resources/AppName",
                pri + $"|ms-resource://{PackageName}/AppName",
                pri + "|ms-resource:Strings/AppName",
            ]));
        }

        [Test]
        public void UnresolvedResourceNameFallsBackToWindowsDisplayName()
        {
            this.AddPackage("ms-resource:AppName", "Contoso Ltd", @"Assets\Logo.png", windowsDisplayName: "Windows Name");

            Assert.That(this.ReadSingle().DisplayName, Is.EqualTo("Windows Name"));
        }

        [Test]
        public void NoUsableNameFallsBackToTheFolderName()
        {
            this.AddPackage("ms-resource:AppName", "ms-resource:Publisher", @"Assets\Logo.png", windowsDisplayName: "ms-resource:x");

            var app = this.ReadSingle();

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("Folder Name"));
                Assert.That(app.PublisherDisplayName, Is.Empty);
            });
        }

        [Test]
        public void ExternalLocationIsTriedWhenTheInstalledOneHasNoName()
        {
            var external = Directory.CreateDirectory(Path.Combine(this.root, "External")).FullName;
            this.AddPackage("ms-resource:AppName", "Contoso Ltd", @"Assets\Logo.png", effectivePath: external);
            this.AddFile(external, @"Assets\Logo.scale-100.png");
            this.resources.Values[Path.Combine(external, "resources.pri") + $"|ms-resource://{PackageName}/resources/AppName"] = "External Name";

            var app = this.ReadSingle();

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("External Name"));
                Assert.That(app.Logo, Is.EqualTo(Path.Combine(external, @"Assets\Logo.scale-100.png")));
            });
        }

        /// <summary>
        /// Visual Studio Code: the package points to "appx" in the folder of the app, the logo is next to it.
        /// </summary>
        [Test]
        public void LogoNextToTheExternalLocationIsFound()
        {
            var program = Directory.CreateDirectory(Path.Combine(this.root, "Program")).FullName;
            var external = Directory.CreateDirectory(Path.Combine(program, "appx")).FullName;
            this.AddPackage("Code", "Contoso Ltd", @"resources\Logo.png", effectivePath: external);
            this.AddFile(program, @"resources\Logo.png");

            Assert.That(this.ReadSingle().Logo, Is.EqualTo(Path.Combine(program, @"resources\Logo.png")));
        }

        [TestCase("Logo.scale-100.png")]
        [TestCase("Logo.scale-200.png")]
        public void ScaledLogoIsFound(string file)
        {
            var folder = this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png");
            this.AddFile(folder, @"Assets\" + file);

            Assert.That(this.ReadSingle().Logo, Is.EqualTo(Path.Combine(folder, "Assets", file)));
        }

        [Test]
        public void EnglishScaledLogoIsFound()
        {
            var folder = this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png");
            this.AddFile(folder, @"en-us\Assets\Logo.scale-100.png");

            Assert.That(this.ReadSingle().Logo, Is.EqualTo(Path.Combine(folder, @"en-us\Assets\Logo.scale-100.png")));
        }

        [Test]
        public void MissingLogoFileIsNoLogo()
        {
            this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png");

            Assert.That(this.ReadSingle().Logo, Is.Null);
        }

        [Test]
        public void SystemSignedIsProtected()
        {
            this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png", systemSigned: true);

            Assert.That(this.ReadSingle().IsProtected, Is.True);
        }

        [Test]
        public void PackageWithoutManifestIsSkippedQuietly()
        {
            this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png", manifest: null);

            Assert.Multiple(() =>
            {
                Assert.That(this.Read(), Is.Empty);
                Assert.That(this.errors, Is.Empty);
            });
        }

        [TestCase("<Package><broken")]
        [TestCase("<Package xmlns=\"urn:x\"><Properties><DisplayName>No logo</DisplayName></Properties></Package>")]
        [TestCase("<Package xmlns=\"urn:x\"><Other /></Package>")]
        public void UnreadableManifestIsSkippedAndReported(string manifest)
        {
            // A manifest without Logo or Properties is skipped too: BCU's rule, kept.
            this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png", manifest: manifest);

            Assert.Multiple(() =>
            {
                Assert.That(this.Read(), Is.Empty);
                Assert.That(this.errors, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void OnePackageFailingDoesNotHideTheOthers()
        {
            this.AddPackage("Broken", "Contoso Ltd", @"Assets\Logo.png", manifest: "<broken", name: "Contoso.Broken");
            this.AddPackage("Photo Studio", "Contoso Ltd", @"Assets\Logo.png");

            Assert.That(this.Read().Select(app => app.DisplayName), Is.EqualTo((string[])["Photo Studio"]));
        }

        private static string Manifest(string displayName, string publisher, string logo)
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>"
                + "<Package xmlns=\"http://schemas.microsoft.com/appx/manifest/foundation/windows10\"><Properties>"
                + $"<DisplayName>{displayName}</DisplayName><PublisherDisplayName>{publisher}</PublisherDisplayName><Logo>{logo}</Logo>"
                + "</Properties></Package>";
        }

        private void AddFile(string folder, string relativePath)
        {
            var path = Path.Combine(folder, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "png");
        }

        private string AddPackage(
            string displayName,
            string publisher,
            string logo,
            string? windowsDisplayName = null,
            string? effectivePath = null,
            bool systemSigned = false,
            string? manifest = "",
            string name = PackageName)
        {
            var folder = Directory.CreateDirectory(Path.Combine(this.root, name)).FullName;

            if (manifest is not null)
            {
                var contents = manifest;

                if (contents.Length == 0)
                    contents = Manifest(displayName, publisher, logo);

                File.WriteAllText(Path.Combine(folder, "AppxManifest.xml"), contents);
            }

            this.catalog.Packages.Add(new StorePackage(
                name + "_1.0.0.0_x64__abc",
                name,
                windowsDisplayName,
                null,
                folder,
                effectivePath ?? folder,
                "Folder Name",
                systemSigned));

            return folder;
        }

        private IReadOnlyList<StoreApp> Read()
        {
            return new StoreAppReader(this.catalog, this.resources).ReadApps(this.errors.Add);
        }

        private StoreApp ReadSingle()
        {
            return this.Read().Single();
        }
    }
}