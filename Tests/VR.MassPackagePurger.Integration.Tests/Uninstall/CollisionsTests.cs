using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Tests.Shared;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Integration.Tests.Uninstall
{
    public class CollisionsTests
    {
        [TestCase(UninstallerType.InnoSetup, UninstallerType.Nsis, true)]
        [TestCase(UninstallerType.InnoSetup, UninstallerType.InnoSetup, false)]
        [TestCase(UninstallerType.Msiexec, UninstallerType.InnoSetup, true)]
        [TestCase(UninstallerType.Msiexec, UninstallerType.WindowsUpdate, false)]
        [TestCase(UninstallerType.WindowsUpdate, UninstallerType.Msiexec, false)]
        [TestCase(UninstallerType.Msiexec, UninstallerType.Chocolatey, false)]
        [TestCase(UninstallerType.Oculus, UninstallerType.Unknown, false)]
        public void KindsBesideEachOther(UninstallerType kind, UninstallerType running, bool expected)
        {
            Assert.That(CanRunBeside(Create(kind, "One"), Create(running, "Two")), Is.EqualTo(expected));
        }

        [TestCase(@"C:\Apps\Studio", @"C:\Apps\Studio Two", true)]
        [TestCase(@"C:\Apps\Studio", @"C:\Apps\Studio\Plugin", false)]
        [TestCase(@"C:\Apps\Studio\Plugin", @"C:\Apps\Studio", false)]
        public void FoldersBesideEachOther(string folder, string running, bool expected)
        {
            Assert.That(CanRunBeside(Create(UninstallerType.InnoSetup, "One", folder), Create(UninstallerType.Nsis, "Two", running)), Is.EqualTo(expected));
        }

        private static bool CanRunBeside(AppEntry app, AppEntry running)
        {
            return Collisions.CanRunBeside(app, [running], new FakeProcessRunner());
        }

        private static AppEntry Create(UninstallerType kind, string publisher, string? folder = null)
        {
            return new() { UninstallerKind = kind, Publisher = publisher, InstallLocation = folder };
        }
    }
}
