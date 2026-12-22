using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Details
{
    public class AppDetailsTests
    {
        private DirectoryInfo root = null!;

        [SetUp]
        public void CreateFolder()
        {
            this.root = Directory.CreateTempSubdirectory("MppDetails_");
        }

        [TearDown]
        public void DeleteFolder()
        {
            this.root.Delete(true);
        }

        [Test]
        public void OneDetailLeadsToTheNext()
        {
            // Folder -> programs -> uninstaller -> its kind
            this.Add("Studio.exe", 3000);
            var uninstaller = this.Add("unins000.exe", 1000);
            this.Add("unins000.dat", 96);
            var installed = new DateTime(2024, 5, 6, 7, 8, 9);
            File.SetCreationTime(uninstaller, installed);
            var app = new AppEntry { RawDisplayName = "Studio", InstallLocation = this.root.FullName };

            this.AddAll(app);

            Assert.Multiple(() =>
            {
                Assert.That(app.SortedExecutables!.Select(Path.GetFileName), Is.EqualTo((string[])["Studio.exe", "unins000.exe"]));
                Assert.That(app.UninstallString, Is.EqualTo(uninstaller));
                Assert.That(app.UninstallerKind, Is.EqualTo(UninstallerType.InnoSetup));
                Assert.That(app.EstimatedSize, Is.EqualTo(FileSize.FromKilobytes(4)));
                Assert.That(app.InstallDate, Is.EqualTo(installed));
            });
        }

        [Test]
        public void ReliableDetailsGuessNoUninstaller()
        {
            this.Add("uninstall.exe", 10);
            var app = new AppEntry { RawDisplayName = "Studio", InstallLocation = this.root.FullName };

            new AppDetails(new AppScanOptions(), new ProgramFolders([]), HelperPrograms.OfThisApp).AddReliable(app);

            Assert.That(app.UninstallString, Is.Null.Or.Empty);
        }

        [Test]
        public void AppWithoutUninstallerIsRemovedByOurHelper()
        {
            this.Add("Studio.exe", 10);
            var app = new AppEntry { RawDisplayName = "Studio", InstallLocation = this.root.FullName };

            this.AddAll(app);

            Assert.Multiple(() =>
            {
                Assert.That(app.UninstallerKind, Is.EqualTo(UninstallerType.SimpleDelete));
                Assert.That(app.UninstallString, Is.EqualTo($"\"C:\\Mpp\\UniversalUninstaller.exe\" \"{this.root.FullName}\\\""));
                Assert.That(app.QuietUninstallString, Is.EqualTo($"\"C:\\Mpp\\UniversalUninstaller.exe\" /Q \"{this.root.FullName}\\\""));
            });
        }

        /// <summary>
        /// Store apps without a logo were shown with the icon of this program.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public void OnlyTheUninstallerOfTheAppGivesItsIcon(bool isOurs)
        {
            var program = Path.Combine(this.root.FullName, "StoreAppHelper.exe");
            File.Copy(Path.Combine(Environment.SystemDirectory, "notepad.exe"), program);
            var helpers = new HelperPrograms(@"C:\Mpp");

            if (isOurs)
                helpers = new HelperPrograms(this.root.FullName.ToUpperInvariant());

            var app = new AppEntry { RawDisplayName = "App", UninstallerKind = UninstallerType.StoreApp, UninstallString = $"\"{program}\" /uninstall \"App_1\"" };

            new AppDetails(new AppScanOptions(), new ProgramFolders([]), helpers).AddAll(app);

            Assert.That(app.GetIcon() is null, Is.EqualTo(isOurs));
        }

        /// <summary>
        /// All Steam games got the date of our helper, so all looked installed on the day of this program's last update.
        /// </summary>
        [Test]
        public void SteamGameHasTheDateOfItsFolder()
        {
            var created = new DateTime(2020, 2, 3, 4, 5, 6);
            this.root.CreationTime = created;
            var shared = Environment.ProcessPath;
            var app = new AppEntry
            {
                RawDisplayName = "Game",
                RatingId = "Steam App 440",
                UninstallerKind = UninstallerType.Steam,
                UninstallString = $"\"{shared}\" steam://uninstall/440",
                InstallLocation = this.root.FullName,
            };

            this.AddAll(app);

            Assert.Multiple(() =>
            {
                Assert.That(app.InstallDate, Is.EqualTo(created));
                Assert.That(app.UninstallString, Is.EqualTo("\"C:\\Mpp\\SteamHelper.exe\" uninstall 440"));
                Assert.That(app.QuietUninstallString, Is.EqualTo("\"C:\\Mpp\\SteamHelper.exe\" uninstall /silent 440"));
            });
        }

        [TestCase(true, "/K ")]
        [TestCase(false, "")]
        public void NsisIsClickedThrough(bool endStuck, string argument)
        {
            var app = new AppEntry { RawDisplayName = "Studio", UninstallerKind = UninstallerType.Nsis, UninstallString = @"C:\Gone\uninst.exe" };

            new AppDetails(new AppScanOptions { ClickThrough = true, EndStuck = endStuck }, new ProgramFolders([]), new HelperPrograms(@"C:\Mpp")).AddAll(app);

            Assert.That(app.QuietUninstallString, Is.EqualTo($"\"C:\\Mpp\\UninstallerAutomatizer.exe\" Nsis {argument}C:\\Gone\\uninst.exe"));
        }

        private string Add(string name, int size)
        {
            var path = Path.Combine(this.root.FullName, name);
            File.WriteAllBytes(path, new byte[size]);

            return path;
        }

        private void AddAll(AppEntry app)
        {
            new AppDetails(new AppScanOptions { ClickThrough = true }, new ProgramFolders([]), new HelperPrograms(@"C:\Mpp")).AddAll(app);
        }
    }
}