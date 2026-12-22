using VR.MassPackagePurger.Native.Shell;
using VR.MassPackagePurger.Startup.WindowsServices;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    public class ServiceEntryTests
    {
        private FakeServiceManager services = null!;
        private ServiceEntrySource source = null!;

        [SetUp]
        public void SetUp()
        {
            this.services = new();
            this.services.Services.Add(new("ToolSvc", "Tool service", @"""C:\Missing\svc.exe"" -run", true));
            this.source = new(this.services);
        }

        [Test]
        public void ServicesOfWindowsAreLeftOut()
        {
            this.services.Services.Add(new("Spooler", "Print Spooler", WindowsFolders.SystemDirectory.ToUpperInvariant() + @"\spoolsv.exe", true));
            var entry = this.source.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(entry.Name, Is.EqualTo("ToolSvc"));
                Assert.That(entry.EntryName, Is.EqualTo("Tool service"));
                Assert.That(entry.CommandFilePath, Is.EqualTo(@"C:\Missing\svc.exe"));
                Assert.That(entry.FullPath, Is.EqualTo(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\ToolSvc"));
            });
        }

        [Test]
        public void ChangesReachTheService()
        {
            var entry = this.source.Read().Single();
            entry.SetEnabled(false);
            var isAutomatic = this.services.Services[0].StartsAutomatically;
            this.services.SetEnabled("ToolSvc", true);
            entry.Refresh();

            Assert.Multiple(() =>
            {
                Assert.That(isAutomatic, Is.False);
                Assert.That(entry.IsEnabled, Is.True);
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DeletedAlsoWhenItCanNotBeSwitchedOff(bool failsToSwitch)
        {
            this.services.FailsToSwitch = failsToSwitch;
            var entry = this.source.Read().Single();
            entry.Delete();

            Assert.That(entry.Exists(), Is.False);
        }

        [Test]
        public void RealServicesAreReadOnlyRead()
        {
            var manager = new ServiceManager();

            Assert.Multiple(() =>
            {
                Assert.That(manager.GetAll().Select(service => service.Name), Does.Contain("EventLog"));
                Assert.That(manager.Find("EventLog"), Is.EqualTo(manager.GetAll().Single(service => service.Name == "EventLog")));
                Assert.That(manager.Find(@"Mpp 'missing' \ service"), Is.Null);
            });
        }
    }
}
