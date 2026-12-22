
using Microsoft.Win32;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.Registry;
using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class RegisteredAppsTests
    {
        private static readonly Guid Product = new("a5dffaed-47e1-4864-9165-e3dc908646fa");

        private string path = string.Empty;

        [SetUp]
        public void CreateKey()
        {
            this.path = @"Software\MppRegisteredApps_" + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void DeleteKey()
        {
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(this.path, false);
        }

        [Test]
        public void EverythingTheKeySays()
        {
            this.Add("Studio", ("DisplayName", "Studio"), ("DisplayVersion", "1.2.0"), ("Publisher", "Contoso"), ("UninstallString", @"C:\Gone\uninst.exe"),
                ("InstallDate", "20260203"), ("EstimatedSize", 2048), ("NoRemove", 1), ("SystemComponent", "1"), ("HelpLink", "https://help.example"),
                ("URLInfoAbout", "none"));

            var app = this.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("Studio"));
                Assert.That(app.Publisher, Is.EqualTo("Contoso"));
                Assert.That(app.InstallDate, Is.EqualTo(new DateTime(2026, 2, 3)));
                Assert.That(app.EstimatedSize, Is.EqualTo(FileSize.FromKilobytes(2048)));
                Assert.That(app.IsProtected, Is.True);
                Assert.That(app.SystemComponent, Is.True);
                Assert.That(app.IsRegistered, Is.True);
                Assert.That(app.AboutUrl, Is.EqualTo("https://help.example"));
                Assert.That(app.RegistryPath, Is.EqualTo($@"HKEY_CURRENT_USER\{this.path}\Studio"));
                Assert.That(app.Is64Bit, Is.EqualTo(MachineType.X64));
            });
        }

        [Test]
        public void HiddenCommandIsFound()
        {
            this.Add("Studio", ("DisplayName", "Studio"), ("UninstallString_hidden", "hidden.exe"));

            Assert.That(this.Read().Single().UninstallString, Is.EqualTo("hidden.exe"));
        }

        [Test]
        public void KeyWithoutAnAppIsLeftOut()
        {
            this.Add("Notes", ("Setting", "1"));

            Assert.That(this.Read(), Is.Empty);
        }

        [Test]
        public void ProductWithNothingButItsNameIsMsi()
        {
            this.Add(Product.ToString("B"), ("DisplayName", "Runtime"));

            var app = this.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.UninstallerKind, Is.EqualTo(UninstallerType.Msiexec));
                Assert.That(app.BundleProviderKey, Is.EqualTo(Product));
            });
        }

        [TestCase("20263112", 31)]
        [TestCase("20261231", 31)]
        [TestCase("2026123", 0)]
        [TestCase("20269999", 0)]
        public void DateWithDayAndMonthSwapped(string text, int day)
        {
            this.Add("Studio", ("DisplayName", "Studio"), ("InstallDate", text));
            var expected = default(DateTime);

            if (day > 0)
                expected = new DateTime(2026, 12, day);

            Assert.That(this.Read().Single().InstallDate, Is.EqualTo(expected));
        }

        [Test]
        public void DamagedValuesDoNotHideTheApp()
        {
            this.Add("Studio", ("DisplayName", "Studio"), ("EstimatedSize", "a lot"), ("NoRemove", "maybe"), ("SystemComponent", new byte[] { 1 }));

            Assert.That(this.Read().Single().EstimatedSize, Is.EqualTo(FileSize.Empty));
        }

        [Test]
        public void MissingListIsEmpty()
        {
            Assert.That(this.Read(), Is.Empty);
        }

        private void Add(string name, params (string Name, object Value)[] values)
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey($@"{this.path}\{name}");

            foreach (var (valueName, value) in values)
                key.SetValue(valueName, value);
        }

        private IReadOnlyList<AppEntry> Read()
        {
            return new RegisteredApps(new HashSet<Guid> { Product }).Read([new(RegistryHive.CurrentUser, this.path, MachineType.X64)], CancellationToken.None);
        }
    }
}
