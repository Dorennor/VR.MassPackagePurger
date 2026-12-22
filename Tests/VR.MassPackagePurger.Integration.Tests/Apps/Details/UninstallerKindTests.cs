using System;
using System.IO;
using System.Text;
using UninstallTools;

using VR.MassPackagePurger.Apps.Details.Install;
using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Details
{
    /// <summary>
    /// How the kind of an uninstaller is found out. Inno Setup and NSIS are detected
    /// from files, so those tests use fake uninstallers in a temp folder: nothing runs.
    /// </summary>
    public class UninstallerKindTests
    {
        private string root = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            this.root = Path.Combine(Path.GetTempPath(), "MppTypeDetection_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.root);
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(this.root, true);
        }

        [TestCase(@"MsiExec.exe /X{A5DFFAED-47E1-4864-9165-E3DC908646FA}")]
        [TestCase(@"msiexec /x {A5DFFAED-47E1-4864-9165-E3DC908646FA}")]
        [TestCase(@"""C:\ProgramData\Package Cache\{33d1fd90-4274-48a1-9bc1-97e33d9c2d6f}\vcredist_x86.exe"" /uninstall")]
        [TestCase(@"C:\Installers\app.msi")]
        public void MsiCommands(string command)
        {
            Assert.That(UninstallerKind.Detect(command), Is.EqualTo(UninstallerType.Msiexec));
        }

        [Test]
        public void SdbInst()
        {
            var kind = UninstallerKind.Detect(@"C:\Windows\system32\sdbinst.exe -u ""C:\Windows\AppPatch\Custom\app.sdb""");

            Assert.That(kind, Is.EqualTo(UninstallerType.SdbInst));
        }

        [Test]
        public void InstallShield()
        {
            var command = @"""C:\Program Files (x86)\InstallShield Installation Information\{0A1B2C3D-0000-1111-2222-333344445555}\setup.exe"" -runfromtemp -removeonly";

            Assert.That(UninstallerKind.Detect(command), Is.EqualTo(UninstallerType.InstallShield));
        }

        [TestCase(@"powershell.exe -ExecutionPolicy Bypass -File C:\App\uninstall.ps1")]
        [TestCase(@"C:\App\uninstall.ps1")]
        public void PowerShell(string command)
        {
            Assert.That(UninstallerKind.Detect(command), Is.EqualTo(UninstallerType.PowerShell));
        }

        [Test]
        public void InnoSetupNeedsItsUninstallLog()
        {
            var uninstaller = this.CreateFile("unins000.exe", "MZ fake Inno Setup uninstaller");
            this.CreateFile("unins000.dat", "log");

            Assert.That(UninstallerKind.Detect($"\"{uninstaller}\""), Is.EqualTo(UninstallerType.InnoSetup));
        }

        [Test]
        public void InnoSetupNameWithoutLogIsNotInno()
        {
            var uninstaller = this.CreateFile("unins001.exe", "MZ fake uninstaller");

            Assert.That(UninstallerKind.Detect($"\"{uninstaller}\""), Is.EqualTo(UninstallerType.Unknown));
        }

        [Test]
        public void NsisIsFoundByItsMarker()
        {
            var uninstaller = this.CreateFile("uninstall.exe", "MZ ... Nullsoft.NSIS.exehead ...");

            Assert.That(UninstallerKind.Detect($"\"{uninstaller}\" /S"), Is.EqualTo(UninstallerType.Nsis));
        }

        [Test]
        public void NsisMarkerAcrossTheReadBufferIsFound()
        {
            // The marker straddles the 1 MiB read buffer: "Null" at its end, "soft" at the start of the next read.
            var bytes = new byte[(1024 * 1024) + 64];
            Encoding.ASCII.GetBytes("Nullsoft").CopyTo(bytes, (1024 * 1024) - 4);
            var uninstaller = Path.Combine(this.root, "uninst.exe");
            File.WriteAllBytes(uninstaller, bytes);

            Assert.That(UninstallerKind.Detect($"\"{uninstaller}\""), Is.EqualTo(UninstallerType.Nsis));
        }

        [Test]
        public void MissingFileIsUnknown()
        {
            var command = $"\"{Path.Combine(this.root, "gone.exe")}\" /S";

            Assert.That(UninstallerKind.Detect(command), Is.EqualTo(UninstallerType.Unknown));
        }

        [Test]
        public void NoUninstallerButAFolderMeansSimpleDelete()
        {
            var entry = new AppEntry { InstallLocation = this.root };

            new AppDetails(new AppScanOptions(), new ProgramFolders([]), HelperPrograms.OfThisApp).AddAll(entry);

            Assert.That(entry.UninstallerKind, Is.EqualTo(UninstallerType.SimpleDelete));
        }

        [Test]
        public void KnownKindIsKept()
        {
            var entry = new AppEntry
            {
                UninstallString = @"MsiExec.exe /X{A5DFFAED-47E1-4864-9165-E3DC908646FA}",
                UninstallerKind = UninstallerType.Steam,
            };

            new AppDetails(new AppScanOptions(), new ProgramFolders([]), HelperPrograms.OfThisApp).AddAll(entry);

            Assert.That(entry.UninstallerKind, Is.EqualTo(UninstallerType.Steam));
        }

        private string CreateFile(string name, string content)
        {
            var path = Path.Combine(this.root, name);
            File.WriteAllText(path, content, Encoding.ASCII);

            return path;
        }
    }
}
