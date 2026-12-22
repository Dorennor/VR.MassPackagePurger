using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class AppInfoTextTests
    {
        [Test]
        public void LineHasBcuFieldOrder()
        {
            var app = new InstalledApp(new AppEntry())
            {
                Name = "Demo",
                Publisher = "Dorennor",
                Version = "1.2",
                InstallDate = new DateTime(2026, 12, 17, 14, 5, 0),
                InstallDateHasTime = true,
                SizeBytes = 3 * 1024 * 1024,
                RegistryPath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Demo",
                UninstallerKind = "Inno Setup",
                UninstallString = "unins000.exe",
            };

            var line = AppInfoText.ToLine(app);

            Assert.That(line, Is.EqualTo(@"Demo | Dorennor | 1.2 | 2026-12-17 14:05 | 3.0 MB | HKEY_LOCAL_MACHINE\SOFTWARE\Demo | Inno Setup | unins000.exe |  | "));
        }

        [Test]
        public void DayOnlyDateHasNoTime()
        {
            var app = new InstalledApp(new AppEntry()) { Name = "Demo", InstallDate = new DateTime(2026, 12, 17) };

            Assert.That(AppInfoText.ToLine(app), Does.Contain("| 2026-12-17 |"));
        }
    }
}