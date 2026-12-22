using System;
using System.Diagnostics;
using System.IO;

using UninstallTools;
using UninstallTools.Uninstaller;

namespace VR.MassPackagePurger.Integration.Tests.Core
{
    /// <summary>
    /// The exact process BCU's RunUninstaller would start for an entry (UninstallManager.CreateUninstallStartInfo):
    /// quiet or loud, window style. Nothing is started.
    /// </summary>
    public class UninstallStartInfoTests
    {
        private string root = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            this.root = Path.Combine(Path.GetTempPath(), "MppStartInfo_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.root);
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(this.root, true);
        }

        [Test]
        public void QuietCommandWhenAskedAndAvailable()
        {
            // A path with spaces must exist (BCU asserts it in debug builds).
            var uninstaller = Path.Combine(Directory.CreateDirectory(Path.Combine(this.root, "Program Files", "App")).FullName, "unins000.exe");
            File.WriteAllText(uninstaller, "MZ");
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = UninstallerType.InnoSetup,
                UninstallString = $"\"{uninstaller}\"",
                QuietUninstallString = $"\"{uninstaller}\" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART",
            };

            var start = UninstallManager.CreateUninstallStartInfo(entry, true);

            Assert.Multiple(() =>
            {
                Assert.That(start.FileName, Is.EqualTo(uninstaller));
                Assert.That(start.Arguments.Trim(), Is.EqualTo("/VERYSILENT /SUPPRESSMSGBOXES /NORESTART"));
                Assert.That(start.UseShellExecute, Is.True);
                Assert.That(start.WindowStyle, Is.EqualTo(ProcessWindowStyle.Normal));
            });
        }

        [Test]
        public void LoudCommandWhenQuietIsNotAsked()
        {
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = UninstallerType.Msiexec,
                UninstallString = "MsiExec.exe /X{A5DFFAED-47E1-4864-9165-E3DC908646FA}",
                QuietUninstallString = "MsiExec.exe /qb /X{a5dffaed-47e1-4864-9165-e3dc908646fa} REBOOT=ReallySuppress /norestart",
            };

            var start = UninstallManager.CreateUninstallStartInfo(entry, false);

            Assert.Multiple(() =>
            {
                Assert.That(start.FileName, Is.EqualTo("MsiExec.exe"));
                Assert.That(start.Arguments.Trim(), Is.EqualTo("/X{A5DFFAED-47E1-4864-9165-E3DC908646FA}"));
            });
        }

        // Windows registers most MSI products with the "change" command.
        [TestCase("MsiExec.exe /I{A5DFFAED-47E1-4864-9165-E3DC908646FA}", "/X{A5DFFAED-47E1-4864-9165-E3DC908646FA}")]
        [TestCase("msiexec /i {A5DFFAED-47E1-4864-9165-E3DC908646FA}", "/X{A5DFFAED-47E1-4864-9165-E3DC908646FA}")]
        [TestCase("MsiExec.exe /I{A5DFFAED-47E1-4864-9165-E3DC908646FA} REMOVE=ALL", "/I{A5DFFAED-47E1-4864-9165-E3DC908646FA} REMOVE=ALL")]
        public void LoudMsiIsRemovedNotChanged(string command, string expectedArguments)
        {
            var entry = new ApplicationUninstallerEntry { UninstallerKind = UninstallerType.Msiexec, UninstallString = command };

            var start = UninstallManager.CreateUninstallStartInfo(entry, false);

            Assert.That(start.Arguments.Trim(), Is.EqualTo(expectedArguments));
        }

        [Test]
        public void LoudCommandWhenThereIsNoQuietOne()
        {
            var entry = new ApplicationUninstallerEntry { UninstallString = @"""C:\App\uninstall.exe"" /remove" };

            var start = UninstallManager.CreateUninstallStartInfo(entry, true);

            Assert.That(start.Arguments.Trim(), Is.EqualTo("/remove"));
        }

        [TestCase(UninstallerType.Steam)]
        [TestCase(UninstallerType.WindowsUpdate)]
        [TestCase(UninstallerType.StoreApp)]
        [TestCase(UninstallerType.PowerShell)]
        public void QuietCommandLineToolsStartMinimized(UninstallerType kind)
        {
            var entry = new ApplicationUninstallerEntry
            {
                UninstallerKind = kind,
                QuietUninstallString = @"""C:\Tools\helper.exe"" uninstall 123",
            };

            var start = UninstallManager.CreateUninstallStartInfo(entry, true);

            Assert.That(start.WindowStyle, Is.EqualTo(ProcessWindowStyle.Minimized));
        }

        [Test]
        public void UnparsableCommandRunsAsAWholeThroughTheShell()
        {
            var entry = new ApplicationUninstallerEntry { UninstallString = @"""C:\App\unins000.exe /S" };

            var start = UninstallManager.CreateUninstallStartInfo(entry, false);

            Assert.Multiple(() =>
            {
                Assert.That(start.FileName, Is.EqualTo(@"""C:\App\unins000.exe /S"));
                Assert.That(start.UseShellExecute, Is.True);
            });
        }

        [Test]
        public void NoCommandMeansNoWayToUninstall()
        {
            var entry = new ApplicationUninstallerEntry { InstallLocation = @"C:\App" };

            Assert.Throws<NoWayToUninstallException>(() => UninstallManager.CreateUninstallStartInfo(entry, true));
        }

        [Test]
        public void LoudNsisRunsTheOriginalUnchanged()
        {
            var uninstaller = Path.Combine(this.root, "uninst.exe");
            File.WriteAllText(uninstaller, "MZ Nullsoft fake");
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = "Some App",
                UninstallerKind = UninstallerType.Nsis,
                UninstallString = $"\"{uninstaller}\"",
            };

            var start = UninstallManager.CreateUninstallStartInfo(entry, false);

            Assert.Multiple(() =>
            {
                Assert.That(start.FileName, Is.EqualTo(uninstaller));
                Assert.That(start.Arguments.Trim(), Is.Empty);
            });
        }
    }
}
