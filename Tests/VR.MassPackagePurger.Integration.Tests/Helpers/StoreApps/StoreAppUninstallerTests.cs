using VR.MassPackagePurger.Helpers.StoreApps;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.StoreApps
{
    /// <summary>
    /// Removing a Store app through a fake catalog: what gets removed and how each result is reported.
    /// </summary>
    public class StoreAppUninstallerTests
    {
        private const string FullName = "Contoso.PhotoStudio_1.0.0.0_x64__abc";

        private FakePackageCatalog catalog = null!;

        private StringWriter output = null!;

        [SetUp]
        public void CreateCatalog()
        {
            this.catalog = new FakePackageCatalog();
            this.output = new StringWriter();
        }

        [TearDown]
        public void DisposeOutput()
        {
            this.output.Dispose();
        }

        [Test]
        public void RemovesExactlyThatPackage()
        {
            this.Uninstaller().Uninstall(FullName);

            Assert.Multiple(() =>
            {
                Assert.That(this.catalog.Removed, Is.EqualTo((string[])[FullName]));
                Assert.That(this.output.ToString(), Does.Contain($"Uninstalling \"{FullName}\""));
                Assert.That(this.output.ToString(), Does.Contain("Uninstallation completed successfully"));
            });
        }

        [Test]
        public void ErrorReportsCodeAndTextAndThrowsIo()
        {
            this.catalog.Removal = new PackageRemoval(PackageRemovalStatus.Error, "Error", "0x80073CFA", "Removal failed.");

            var error = Assert.Throws<IOException>(() => this.Uninstaller().Uninstall(FullName));

            Assert.Multiple(() =>
            {
                Assert.That(error?.Message, Is.EqualTo("Removal failed."));
                Assert.That(this.output.ToString(), Does.Contain("Error code: 0x80073CFA"));
                Assert.That(this.output.ToString(), Does.Contain("Error text: Removal failed."));
            });
        }

        [Test]
        public void CanceledIsACancel()
        {
            this.catalog.Removal = new PackageRemoval(PackageRemovalStatus.Canceled, "Canceled", string.Empty, string.Empty);

            Assert.Throws<OperationCanceledException>(() => this.Uninstaller().Uninstall(FullName));
            Assert.That(this.output.ToString(), Does.Contain("Uninstallation was cancelled"));
        }

        [Test]
        public void UnexpectedStatusIsAnIoError()
        {
            this.catalog.Removal = new PackageRemoval(PackageRemovalStatus.Other, "Started", string.Empty, string.Empty);

            Assert.Throws<IOException>(() => this.Uninstaller().Uninstall(FullName));
            Assert.That(this.output.ToString(), Does.Contain("Invalid status: Started"));
        }

        [Test]
        public void ShellResourceStringsGiveEmptyForAMissingFile()
        {
            // The real adapter, read-only: a resources.pri that doesn't exist.
            var missing = Path.Combine(Path.GetTempPath(), "MppStore_" + Guid.NewGuid().ToString("N"), "resources.pri");

            Assert.That(new ShellResourceStrings().Load(missing, "ms-resource://x/resources/Name"), Is.Empty);
        }

        private StoreAppUninstaller Uninstaller()
        {
            return new StoreAppUninstaller(this.catalog, this.output);
        }
    }
}