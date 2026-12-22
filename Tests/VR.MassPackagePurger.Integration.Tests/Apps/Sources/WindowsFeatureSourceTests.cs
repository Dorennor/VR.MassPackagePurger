using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.WindowsFeatures;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class WindowsFeatureSourceTests
    {
        [Test]
        public void OnlyFeaturesThatAreOn()
        {
            var features = new FakeWindowsFeatures(() => [new("NetFx3", ".NET Framework 3.5", true), new("Telnet", "Telnet", false), new("Plain", "", true)]);

            var apps = new WindowsFeatureSource(features).Read();

            Assert.Multiple(() =>
            {
                Assert.That(apps.Select(app => app.DisplayName), Is.EqualTo((string[])[".NET Framework 3.5", "Plain"]));
                Assert.That(apps[0].UninstallerKind, Is.EqualTo(UninstallerType.WindowsFeature));
                Assert.That(apps[0].UninstallString, Is.EqualTo("Dism.exe /norestart /online /disable-feature /featurename=\"NetFx3\""));
                Assert.That(apps[0].QuietUninstallString, Does.Contain("/quiet"));
            });
        }

        [Test]
        public void FailedQueryIsReportedWithItsReason()
        {
            var features = new FakeWindowsFeatures(() => throw new UnauthorizedAccessException("denied"));

            var error = Assert.Throws<IOException>(() => new WindowsFeatureSource(features).Read());

            Assert.That(error!.InnerException, Is.TypeOf<UnauthorizedAccessException>());
        }

        [Test]
        public void HangingQueryIsGivenUp()
        {
            using var release = new ManualResetEventSlim();
            var features = new FakeWindowsFeatures(() =>
            {
                release.Wait();

                return [];
            });

            Assert.Throws<TimeoutException>(() => new WindowsFeatureSource(features, TimeSpan.FromMilliseconds(50)).Read());
            release.Set();
        }

        /// <summary>
        /// BCU's query silently returned nothing on newer .NET: every Windows has at least one optional feature.
        /// </summary>
        [Test]
        public void WindowsAnswersTheRealQuery()
        {
            Assert.That(new WmiWindowsFeatures().Read(), Is.Not.Empty);
        }
    }
}
