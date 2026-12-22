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
        public void TargetAndArguments_AreRead()
        {
            var target = Path.Combine(this.folder, "програма.exe");
            File.WriteAllText(target, string.Empty);
            var link = Path.Combine(this.folder, "app.lnk");
            TestShortcut.Create(link, target, "-minimized \"два слова\"");

            Assert.Multiple(() =>
            {
                Assert.That(Shortcut.ResolveTarget(link), Is.EqualTo(target).IgnoreCase);
                Assert.That(Shortcut.ReadArguments(link), Is.EqualTo("-minimized \"два слова\""));
            });
        }

        [Test]
        public void BrokenOrMissingFile_HasNoTarget()
        {
            var broken = Path.Combine(this.folder, "broken.lnk");
            File.WriteAllText(broken, "not a shortcut");

            Assert.Multiple(() =>
            {
                Assert.That(Shortcut.ResolveTarget(broken), Is.Empty);
                Assert.That(Shortcut.ReadArguments(broken), Is.Empty);
                Assert.That(Shortcut.ResolveTarget(Path.Combine(this.folder, "missing.lnk")), Is.Empty);
            });
        }
    }
}
