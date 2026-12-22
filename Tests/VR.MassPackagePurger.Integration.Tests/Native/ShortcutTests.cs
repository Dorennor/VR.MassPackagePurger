using System.Runtime.InteropServices;

using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Integration.Tests.Native
{
    public class ShortcutTests
    {
        private string folder = string.Empty;

        [SetUp]
        public void CreateFolder()
        {
            this.folder = Directory.CreateTempSubdirectory("MppShortcut_").FullName;
        }

        [TearDown]
        public void DeleteFolder()
        {
            Directory.Delete(this.folder, true);
        }

        [Test]
        public void Target_IsRead()
        {
            var target = Path.Combine(this.folder, "програма.exe");
            File.WriteAllText(target, string.Empty);
            var link = Path.Combine(this.folder, "app.lnk");
            CreateShortcut(link, target);

            Assert.That(Shortcut.ResolveTarget(link), Is.EqualTo(target).IgnoreCase);
        }

        [Test]
        public void BrokenOrMissingFile_HasNoTarget()
        {
            var broken = Path.Combine(this.folder, "broken.lnk");
            File.WriteAllText(broken, "not a shortcut");

            Assert.Multiple(() =>
            {
                Assert.That(Shortcut.ResolveTarget(broken), Is.Empty);
                Assert.That(Shortcut.ResolveTarget(Path.Combine(this.folder, "missing.lnk")), Is.Empty);
            });
        }

        private static void CreateShortcut(string path, string target)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;

            try
            {
                var link = shell.CreateShortcut(path);
                link.TargetPath = target;
                link.Save();
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }
    }
}
