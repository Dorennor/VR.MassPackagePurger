using UninstallTools;
using UninstallTools.Uninstaller;

using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Core
{
    /// <summary>
    /// MsiExec command lines BCU builds from a product code, and the simulate path that must not start anything.
    /// </summary>
    public class MsiCommandTests
    {
        private static readonly Guid ProductCode = new("12345678-90ab-cdef-1234-567890abcdef");

        [TestCase(MsiUninstallModes.Uninstall, "MsiExec.exe /X{12345678-90ab-cdef-1234-567890abcdef}")]
        [TestCase(MsiUninstallModes.QuietUninstall, "MsiExec.exe /qb /X{12345678-90ab-cdef-1234-567890abcdef} REBOOT=ReallySuppress /norestart")]
        [TestCase(MsiUninstallModes.InstallModify, "MsiExec.exe /I{12345678-90ab-cdef-1234-567890abcdef}")]
        public void CommandPerMode(MsiUninstallModes mode, string expected)
        {
            Assert.That(UninstallManager.GetMsiString(ProductCode, mode), Is.EqualTo(expected));
        }

        [Test]
        public void NoProductCodeNoCommand()
        {
            Assert.Multiple(() =>
            {
                Assert.That(UninstallManager.GetMsiString(Guid.Empty, MsiUninstallModes.Uninstall), Is.Empty);
                Assert.That(new AppEntry().UninstallUsingMsi(MsiUninstallModes.Uninstall, false), Is.EqualTo(-1));
            });
        }

        [Test]
        public void SimulatedMsiUninstallStartsNothing()
        {
            // A product code that is not installed anywhere; with simulate on BCU only waits and reports success.
            var entry = new AppEntry { BundleProviderKey = ProductCode };

            Assert.That(entry.UninstallUsingMsi(MsiUninstallModes.QuietUninstall, true), Is.Zero);
        }

        [Test]
        public void ModifyWithoutPathDoesNothing()
        {
            Assert.That(new AppEntry().Modify(false), Is.EqualTo(-1));
        }

        [Test]
        public void SimulatedModifyStartsNothing()
        {
            var entry = new AppEntry { ModifyPath = @"""C:\NotThere\setup.exe"" /modify" };

            Assert.That(entry.Modify(true), Is.Zero);
        }
    }
}
