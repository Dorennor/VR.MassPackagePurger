using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class OnlineSearchTests
    {
        [Test]
        public void GoogleUsesFullNameWithPlusSpaces()
        {
            var url = OnlineSearch.BuildUrl(SearchSite.Google, "7-Zip 24.08 (x64)", "7-Zip");

            Assert.That(url, Is.EqualTo("https://www.google.com/search?q=7-Zip+24.08+(x64)"));
        }

        [Test]
        public void OtherSitesUseTrimmedNameWithEscapedSpaces()
        {
            var url = OnlineSearch.BuildUrl(SearchSite.SourceForge, "Notepad++ 8.7 (64-bit)", "Notepad++");

            Assert.That(url, Is.EqualTo("https://sourceforge.net/directory/?q=Notepad%2B%2B"));
        }

        [Test]
        public void TooShortTrimmedNameFallsBackToFullName()
        {
            var url = OnlineSearch.BuildUrl(SearchSite.GitHub, "VLC media player", "VLC");

            Assert.That(url, Is.EqualTo("https://github.com/search?q=VLC+media+player"));
        }

        [Test]
        public void EveryUrlUsesHttps()
        {
            foreach (var site in Enum.GetValues<SearchSite>())
                Assert.That(OnlineSearch.BuildUrl(site, "Some App", "Some App"), Does.StartWith("https://"));
        }
    }
}