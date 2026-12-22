using System;

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Details
{
    /// <summary>
    /// The quiet (and generated) uninstall commands per installer type: the golden "this exact command would
    /// run" checks. Nothing runs here.
    /// </summary>
    public class UninstallCommandTests
    {
        private static readonly Guid ProductCode = new("A5DFFAED-47E1-4864-9165-E3DC908646FA");

        [Test]
        public void InnoSetupGetsVerySilentWithoutRestart()
        {
            var entry = new AppEntry
            {
                UninstallerKind = UninstallerType.InnoSetup,
                UninstallString = @"""C:\Program Files\App\unins000.exe"" /LOG",
            };

            AddDetails(entry, true);

            Assert.That(entry.QuietUninstallString,
                Is.EqualTo(@"""C:\Program Files\App\unins000.exe"" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART"));
        }

        [Test]
        public void InnoSetupStaysLoudWhenQuietAutomationIsOff()
        {
            var entry = new AppEntry
            {
                UninstallerKind = UninstallerType.InnoSetup,
                UninstallString = @"""C:\Program Files\App\unins000.exe""",
            };

            AddDetails(entry, false);

            Assert.That(entry.QuietUninstallString, Is.Null.Or.Empty);
        }

        [Test]
        public void MsiGetsBothCommandsFromTheProductCode()
        {
            var entry = new AppEntry
            {
                UninstallerKind = UninstallerType.Msiexec,
                BundleProviderKey = ProductCode,
            };

            AddDetails(entry, true);

            Assert.Multiple(() =>
            {
                Assert.That(entry.UninstallString, Is.EqualTo("MsiExec.exe /X{a5dffaed-47e1-4864-9165-e3dc908646fa}"));
                Assert.That(entry.QuietUninstallString,
                    Is.EqualTo("MsiExec.exe /qb /X{a5dffaed-47e1-4864-9165-e3dc908646fa} REBOOT=ReallySuppress /norestart"));
            });
        }

        [Test]
        public void MsiKeepsTheCommandsTheRegistryGave()
        {
            var entry = new AppEntry
            {
                UninstallerKind = UninstallerType.Msiexec,
                BundleProviderKey = ProductCode,
                UninstallString = "MsiExec.exe /I{A5DFFAED-47E1-4864-9165-E3DC908646FA}",
                QuietUninstallString = "custom quiet",
            };

            AddDetails(entry, true);

            Assert.Multiple(() =>
            {
                Assert.That(entry.UninstallString, Is.EqualTo("MsiExec.exe /I{A5DFFAED-47E1-4864-9165-E3DC908646FA}"));
                Assert.That(entry.QuietUninstallString, Is.EqualTo("custom quiet"));
            });
        }

        [Test]
        public void EdgeDeveloperBuildsGetForceUninstall()
        {
            var entry = new AppEntry
            {
                UninstallString = @"""C:\Program Files (x86)\Microsoft\Edge Beta\Application\setup.exe"" --uninstall --msedge-beta --system-level",
            };

            AddDetails(entry, true);

            Assert.That(entry.QuietUninstallString,
                Is.EqualTo(@"""C:\Program Files (x86)\Microsoft\Edge Beta\Application\setup.exe"" --force-uninstall --msedge-beta --system-level"));
        }

        [Test]
        public void QuietOnlyEntriesGetItAsTheUninstallString()
        {
            var entry = new AppEntry { QuietUninstallString = @"""C:\App\uninstall.exe"" /S" };

            AddDetails(entry, true);

            Assert.That(entry.UninstallString, Is.EqualTo(@"""C:\App\uninstall.exe"" /S"));
        }

        private static void AddDetails(AppEntry entry, bool clickThrough)
        {
            var options = new AppScanOptions { ClickThrough = clickThrough };

            new AppDetails(options, new ProgramFolders([]), HelperPrograms.OfThisApp).AddReliable(entry);
        }
    }
}
