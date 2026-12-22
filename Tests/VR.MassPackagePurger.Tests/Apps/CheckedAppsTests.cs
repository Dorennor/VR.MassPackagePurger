using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class CheckedAppsTests
    {
        [Test]
        public void SameAppKeepsItsCheckWhereverItStands()
        {
            var before = new CheckedApps([App("Ixion")], [App("Ixion"), App("GitHub Desktop")]);

            Assert.That(Find(before, App("Audacity"), App("GitHub Desktop"), App("Ixion")), Is.EqualTo((string[])["Ixion"]));
        }

        [Test]
        public void RemovedAppPassesItsCheckToNobody()
        {
            var before = new CheckedApps([App("Ixion")], [App("Ixion"), App("GitHub Desktop")]);

            Assert.That(Find(before, App("GitHub Desktop")), Is.Empty);
        }

        /// <summary>
        /// The registry key was taken over by something else.
        /// </summary>
        [TestCase("Other", "Ixion.exe")]
        [TestCase("Ixion", "other.exe")]
        public void ChangedAppLosesItsCheck(string name, string uninstaller)
        {
            var before = new CheckedApps([App("Ixion")], [App("Ixion")]);

            Assert.That(Find(before, App(name, "Ixion", uninstaller)), Is.Empty);
        }

        [Test]
        public void AppsThatLookTheSameLoseTheirChecks()
        {
            var twins = new CheckedApps([App("Ixion")], [App("Ixion"), App("Ixion")]);
            var single = new CheckedApps([App("Ixion")], [App("Ixion")]);

            Assert.Multiple(() =>
            {
                Assert.That(Find(twins, App("Ixion")), Is.Empty);
                Assert.That(Find(single, App("Ixion"), App("Ixion")), Is.Empty);
            });
        }

        private static IEnumerable<string> Find(CheckedApps before, params InstalledApp[] apps)
        {
            return before.FindIn(apps).Select(app => app.Name);
        }

        private static InstalledApp App(string name, string? key = null, string? uninstaller = null)
        {
            return new(new AppEntry()) { Name = name, RegistryPath = key ?? name, UninstallString = uninstaller ?? name + ".exe" };
        }
    }
}