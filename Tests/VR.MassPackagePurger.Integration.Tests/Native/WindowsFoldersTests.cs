using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Integration.Tests.Native
{
    public class WindowsFoldersTests
    {
        [Test]
        public void AllFolders_IncludeThoseDotNetDoesNotReturn()
        {
            var folders = WindowsFolders.GetAll();

            Assert.Multiple(() =>
            {
                Assert.That(folders, Has.Some.EndsWith("Printer Shortcuts"));
                Assert.That(folders, Does.Contain(Path.Combine(WindowsFolders.CommonAppData, @"Microsoft\Windows\Templates")).IgnoreCase);
            });
        }

        [Test]
        public void AllFolders_IncludeTheOnesAppsLiveIn()
        {
            var folders = WindowsFolders.GetAll();
            string[] expected =
            [
                WindowsFolders.WindowsDirectory, WindowsFolders.SystemDirectory, WindowsFolders.ProgramFiles, WindowsFolders.ProgramFilesX86,
                WindowsFolders.UserProfile, WindowsFolders.AppData, WindowsFolders.LocalAppData, WindowsFolders.CommonAppData,
                WindowsFolders.Desktop, WindowsFolders.CommonDesktop, WindowsFolders.Startup, WindowsFolders.CommonStartup,
            ];

            Assert.That(expected, Is.SubsetOf(folders));
        }

        [Test]
        public void KnownFolderId_GivesItsPath()
        {
            var windowsFolderId = new Guid("F38BF404-1D43-42F2-9305-67DE0B28FC23");

            Assert.Multiple(() =>
            {
                Assert.That(WindowsFolders.TryGet(windowsFolderId), Is.EqualTo(WindowsFolders.WindowsDirectory).IgnoreCase);
                Assert.That(Path.IsPathFullyQualified(WindowsFolders.Downloads ?? string.Empty), Is.True, WindowsFolders.Downloads);
            });
        }

        [Test]
        public void UnknownFolderId_HasNoPath()
        {
            Assert.That(WindowsFolders.TryGet(Guid.NewGuid()), Is.Null);
        }
    }
}
