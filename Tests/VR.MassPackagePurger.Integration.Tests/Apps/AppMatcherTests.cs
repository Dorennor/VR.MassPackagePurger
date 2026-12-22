
using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Matching;
using VR.MassPackagePurger.Common.Files;

namespace VR.MassPackagePurger.Integration.Tests.Apps
{
    /// <summary>
    /// A wrong match merges two apps into one: the second disappears from the list.
    /// </summary>
    public class AppMatcherTests
    {
        [Test]
        public void SameFolderIsTheSameApp()
        {
            Assert.That(AppMatcher.GetScore(New("Studio", @"C:\Apps\Studio"), New("Something Else", @"c:\apps\studio\")), Is.EqualTo(100));
        }

        [TestCase(@"C:\Apps\Studio\unins000.exe", true)]
        [TestCase("\"C:\\Apps\\Studio\" /remove", true)]
        [TestCase(@"C:\Apps\Studio Two\unins000.exe", false)]
        public void FolderBelongsToTheAppWhoseUninstallerLiesInIt(string command, bool expected)
        {
            var registered = new AppEntry { DisplayName = "Registered Name", UninstallString = command };
            var folder = New("Studio", @"C:\Apps\Studio");
            folder.IsOrphaned = true;

            Assert.That(AppMatcher.GetScore(registered, folder) == 100, Is.EqualTo(expected));
        }

        [Test]
        public void SameNamePublisherAndVersionMatchWithoutAFolder()
        {
            var known = new AppEntry { DisplayName = "Contoso Studio", Publisher = "Contoso", DisplayVersion = "2.4.1", Is64Bit = MachineType.X64 };
            var other = new AppEntry { DisplayName = "Contoso Studio", Publisher = "Contoso", DisplayVersion = "2.4.1.0", Is64Bit = MachineType.X64 };

            Assert.That(AppMatcher.GetScore(known, other), Is.EqualTo(18));
        }

        [Test]
        public void DifferentAppsOfOnePublisherDoNotMatch()
        {
            var known = New("Contoso Studio", @"C:\Apps\Studio");
            var other = New("Fabrikam Player", @"C:\Apps\Player");
            known.Publisher = other.Publisher = "Contoso";

            Assert.That(AppMatcher.GetScore(known, other), Is.Negative);
        }

        private static AppEntry New(string name, string folder)
        {
            return new() { DisplayName = name, InstallLocation = folder };
        }
    }
}
