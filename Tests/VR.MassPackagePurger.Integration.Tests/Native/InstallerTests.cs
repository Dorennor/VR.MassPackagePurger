using VR.MassPackagePurger.Native.Installer;

namespace VR.MassPackagePurger.Integration.Tests.Native
{
    public class InstallerTests
    {
        [Test]
        public void PackedGuid_IsWrittenAsInTheRegistry()
        {
            var id = Guid.Parse("7E1B4C52-90D3-4B6E-A1F7-3C5D8E2A6B01");
            var unpacked = PackedGuid.TryUnpack("25C4B1E73D09E6B41A7FC3D5E8A2B610", out var result);

            Assert.Multiple(() =>
            {
                Assert.That(PackedGuid.Pack(id), Is.EqualTo("25c4b1e73d09e6b41a7fc3d5e8a2b610"));
                Assert.That(unpacked, Is.True);
                Assert.That(result, Is.EqualTo(id));
                Assert.That(PackedGuid.TryUnpack("not an id", out _), Is.False);
            });
        }

        [TestCase("", true, null)]
        [TestCase(@"C:\App\app.exe", true, @"C:\App\app.exe")]
        [TestCase(@"C:\?App\app.exe", true, @"C:\App\app.exe")]
        [TestCase(@"22:\Software\App\Value", true, @"22:\Software\App\Value")]
        [TestCase(@"<\Assembly,version=1", false, null)]
        public void ComponentPath_PlainFormsAreRead(string data, bool understood, string? path)
        {
            var result = InstallerComponents.TryReadPath(data, out var actual);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(understood));
                Assert.That(actual, Is.EqualTo(path));
            });
        }

        [Test]
        public void UnknownProduct_IsNotInstalledAndHasNothing()
        {
            var product = Guid.NewGuid();

            Assert.Multiple(() =>
            {
                Assert.That(InstallerProducts.IsInstalled(product), Is.False);
                Assert.That(InstallerProducts.GetProperty(product, InstallerProperties.ProductName), Is.Null);
                Assert.That(InstallerProducts.GetCertificate(product), Is.Null);
            });
        }

        [Test]
        public void InstalledProducts_HaveNames()
        {
            var products = InstallerProducts.GetAll();

            if (products.Count == 0)
                Assert.Ignore("No MSI products on this machine.");

            Assert.That(products.Any(product => InstallerProducts.GetProperty(product, InstallerProperties.InstalledProductName) is { Length: > 0 }), Is.True);
        }
    }
}
