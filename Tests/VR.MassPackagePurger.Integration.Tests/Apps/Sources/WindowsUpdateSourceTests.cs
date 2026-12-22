using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.WindowsUpdates;
using VR.MassPackagePurger.Helpers.WindowsUpdate;
using VR.MassPackagePurger.Integration.Tests.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class WindowsUpdateSourceTests
    {
        [Test]
        public void UpdateThatCannotBeRemovedIsProtected()
        {
            var id = Guid.NewGuid();
            var installed = new DateTime(2026, 5, 4, 3, 2, 1);
            var agent = new FakeWindowsUpdateAgent();
            agent.Installed.Add(new InstalledUpdate(id.ToString(), 200, "Security Update", false, "https://support.example/kb", 2048, 4096, installed));

            var app = new WindowsUpdateSource(agent, new HelperPrograms(@"C:\Mpp")).Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("Security Update"));
                Assert.That(app.DisplayVersion, Is.EqualTo("200"));
                Assert.That(app.IsUpdate, Is.True);
                Assert.That(app.IsProtected, Is.True);
                Assert.That(app.InstallDate, Is.EqualTo(installed));
                Assert.That(app.BundleProviderKey, Is.EqualTo(id));
                Assert.That(app.EstimatedSize.GetKbSize(), Is.EqualTo(2));
                Assert.That(app.UninstallString, Is.EqualTo($"\"C:\\Mpp\\WinUpdateHelper.exe\" uninstall {id}"));
            });
        }
    }
}
