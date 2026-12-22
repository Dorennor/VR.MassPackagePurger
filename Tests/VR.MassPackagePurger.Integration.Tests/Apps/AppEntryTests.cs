using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Apps
{
    public class AppEntryTests
    {
        [TestCase("\"C:\\Apps\\Studio\\\"", @"C:\Apps\Studio")]
        [TestCase(@" C:\Apps\Studio\ ", @"C:\Apps\Studio")]
        [TestCase("C:/Apps/Studio/", "C:/Apps/Studio")]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void InstallLocationIsCleaned(string? registered, string? expected)
        {
            Assert.That(new AppEntry { InstallLocation = registered }.InstallLocation, Is.EqualTo(expected));
        }

        [Test]
        public void UninstallCommandNamesTheUninstaller()
        {
            var app = new AppEntry { UninstallString = "\"C:\\Apps\\My Studio\\unins000.exe\" /SILENT" };

            Assert.Multiple(() =>
            {
                Assert.That(app.UninstallerFullFilename, Is.EqualTo(@"C:\Apps\My Studio\unins000.exe"));
                Assert.That(app.UninstallerLocation, Is.EqualTo(@"C:\Apps\My Studio"));
            });
        }

        [Test]
        public void KeyNameStandsInForMissingNames()
        {
            var app = new AppEntry { RegistryKeyName = "Studio_is1" };

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("Studio_is1"));
                Assert.That(app.RatingId, Is.EqualTo("Studio_is1"));
                Assert.That(new AppEntry().DisplayName, Is.Empty);
                Assert.That(new AppEntry().RatingId, Is.Null);
            });
        }

        [TestCase("Contoso Inc", "Contoso")]
        [TestCase("Intel(R) Corporation", "Intel")]
        [TestCase(null, "")]
        public void PublisherWithoutItsLegalForm(string? publisher, string expected)
        {
            Assert.That(new AppEntry { Publisher = publisher }.PublisherTrimmed, Is.EqualTo(expected));
        }

        [TestCase("www.contoso.com/Studio", "http://www.contoso.com/Studio")]
        [TestCase("https://Contoso.com/Download/Studio", "https://contoso.com/Download/Studio")]
        [TestCase("ask your administrator", null)]
        [TestCase(null, null)]
        public void AboutAddressKeepsItsPath(string? registered, string? expected)
        {
            Assert.That(new AppEntry { AboutUrl = registered }.GetAboutUri()?.AbsoluteUri, Is.EqualTo(expected));
        }

        [Test]
        public void UninstallerComesLastAmongThePrograms()
        {
            var app = new AppEntry { SortedExecutables = [@"C:\A\UNINS000.exe", @"C:\A\studio.exe"], UninstallerFullFilename = @"C:\A\unins000.exe" };

            Assert.That(app.GetSortedExecutables(), Is.EqualTo((string[])[@"C:\A\studio.exe", @"C:\A\UNINS000.exe"]));
        }

        [Test]
        public void SignedProgramHasACertificate()
        {
            var signed = Path.Combine(AppContext.BaseDirectory, "System.Management.dll");
            var app = new AppEntry { IsValid = true, SortedExecutables = [@"C:\NotThere\a.exe", signed] };
            var before = app.IsCertificateValid(true);

            Assert.Multiple(() =>
            {
                Assert.That(before, Is.Null);
                Assert.That(app.GetCertificate()?.Subject, Does.Contain("Microsoft"));
                Assert.That(app.IsCertificateValid(true), Is.Not.Null);
                Assert.That(new AppEntry { SortedExecutables = [signed] }.GetCertificate(), Is.Null, "not a valid app");
            });
        }

        /// <summary>
        /// Every caught exception is slow and shows up in the debugger's output; most programs are unsigned.
        /// </summary>
        [Test]
        public void UnsignedProgramIsReadWithoutExceptions()
        {
            var thrown = new List<Exception>();
            var testThread = Environment.CurrentManagedThreadId;
            var app = new AppEntry { IsValid = true, SortedExecutables = [@"C:\NotThere\a.exe", typeof(AppEntry).Assembly.Location] };

            void OnThrown(object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
            {
                if (Environment.CurrentManagedThreadId == testThread)
                    thrown.Add(e.Exception);
            }

            AppDomain.CurrentDomain.FirstChanceException += OnThrown;

            try
            {
                Assert.That(app.GetCertificate(), Is.Null);
            }
            finally
            {
                AppDomain.CurrentDomain.FirstChanceException -= OnThrown;
            }

            Assert.That(thrown, Is.Empty);
        }

        [TestCase("MsiExec.exe /X{12345678-90AB-CDEF-1234-567890ABCDEF}", true)]
        [TestCase(@"C:\Setup\studio.msi", true)]
        [TestCase(@"C:\Apps\Studio\unins000.exe", false)]
        [TestCase(null, false)]
        public void WindowsInstallerCommands(string? command, bool expected)
        {
            Assert.That(UninstallCommand.IsWindowsInstaller(command), Is.EqualTo(expected));
        }

        [TestCase("1, 2, 0, 5", "1.2.0.5")]
        [TestCase(" 1.2. 3 ", "1.2.3")]
        [TestCase(null, null)]
        public void VersionsAreCleaned(string? version, string? expected)
        {
            Assert.That(VersionText.Clean(version), Is.EqualTo(expected));
        }
    }
}
