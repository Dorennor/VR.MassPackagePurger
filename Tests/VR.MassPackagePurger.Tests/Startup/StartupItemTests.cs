using VR.MassPackagePurger.Models.Startup;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Tests.Startup
{
    public class StartupItemTests
    {
        [Test]
        public void ShowsRunEntry()
        {
            var location = new RunLocation(@"HKLM\Run", @"HKEY_CURRENT_USER\Software\MppMissing\Run", @"HKEY_CURRENT_USER\Software\MppMissing\Approved")
                { AllUsers = true };
            var item = new StartupItem(RunEntry.FromValue(location, "Tool", @"""C:\Missing\tool.exe"" -run", [location]));

            Assert.Multiple(() =>
            {
                Assert.That(item.Kind, Is.EqualTo(StartupKind.Startup));
                Assert.That(item.Name, Is.EqualTo("Tool"));
                Assert.That(item.Location, Is.EqualTo(@"HKLM\Run"));
                Assert.That(item.CommandFilePath, Is.EqualTo(@"C:\Missing\tool.exe"));
                Assert.That(item.IsEnabled, Is.True);
                Assert.That(item.IsNormal, Is.True);
                Assert.That(item.IsLink, Is.False);
                Assert.That(item.AllUsers, Is.True);
                Assert.That(item.ToString(), Does.Contain("Tool").And.Contain("-run"));
            });
        }
    }
}
