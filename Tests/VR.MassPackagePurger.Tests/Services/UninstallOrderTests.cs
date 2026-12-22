using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class UninstallOrderTests
    {
        [Test]
        public void LoudFirstSimpleDeleteAndUpdatesLast()
        {
            var quiet = CreateApp("Quiet", UninstallerType.Nsis, quietCommand: true);
            var loud = CreateApp("Loud", UninstallerType.Nsis);
            var folder = CreateApp("Folder", UninstallerType.SimpleDelete);
            var update = CreateApp("Update", UninstallerType.Nsis, isUpdate: true);

            var order = UninstallOrder.Sort([new(folder, true), new(update, true), new(quiet, true), new(loud, true)]);

            Assert.That(order.Select(request => request.App.Name), Is.EqualTo((string[])["Loud", "Update", "Quiet", "Folder"]));
        }

        [Test]
        public void BiggerAppsFirstWithinTheSameGroup()
        {
            var small = CreateApp("Small", UninstallerType.Nsis, size: 2 * 1024);
            var big = CreateApp("Big", UninstallerType.Nsis, size: 5L * 1024 * 1024 * 1024);

            var order = UninstallOrder.Sort([new(small, false), new(big, false)]);

            Assert.That(order.Select(request => request.App.Name), Is.EqualTo((string[])["Big", "Small"]));
        }

        private static InstalledApp CreateApp(string name, UninstallerType kind, bool quietCommand = false, bool isUpdate = false, long size = 0)
        {
            var entry = new AppEntry
            {
                DisplayName = name,
                UninstallString = @"C:\x\unins.exe",
                UninstallerKind = kind,
            };

            if (quietCommand)
                entry.QuietUninstallString = @"C:\x\unins.exe /S";

            return new InstalledApp(entry)
            {
                Name = name,
                IsUpdate = isUpdate,
                SizeBytes = size,
                Source = AppSource.Registry,
            };
        }
    }
}