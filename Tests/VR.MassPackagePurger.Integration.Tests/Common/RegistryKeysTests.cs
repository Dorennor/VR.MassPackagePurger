using Microsoft.Win32;

using VR.MassPackagePurger.Common.RegistryKeys;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    /// <summary>
    /// Only on a key of our own below HKCU\Software. Never pass a real key to Delete here: a mistake in its guard would
    /// delete it.
    /// </summary>
    public class RegistryKeysTests
    {
        private string name = null!;
        private string path = null!;

        [SetUp]
        public void CreateKey()
        {
            this.name = "MppTests-" + Guid.NewGuid().ToString("N");
            this.path = @"HKEY_CURRENT_USER\Software\" + this.name;

            using var key = RegistryPath.Create(this.path + @"\Source/One\Child");
            key.SetValue("Folder", "%TEMP%", RegistryValueKind.ExpandString);
            key.SetValue(string.Empty, "Default");
        }

        [TearDown]
        public void DeleteKey()
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + this.name, false);
        }

        [Test]
        public void SlashBelongsToTheName()
        {
            using var key = RegistryPath.Open(this.path);

            Assert.That(key?.GetSubKeyNames(), Is.EqualTo((string[])["Source/One"]));
        }

        [Test]
        public void ShortRootNamesWork()
        {
            Assert.That(RegistryPath.Exists(@"hkcu\Software\" + this.name), Is.True);
        }

        [Test]
        public void KeyDirectlyBelowARootIsNeverDeleted()
        {
            // There is no such key.
            Assert.Throws<ArgumentException>(() => RegistryPath.Delete(@"HKCU\" + this.name));
        }

        [Test]
        public void DeletesTheKeyOnly()
        {
            RegistryPath.Delete(this.path + @"\Source/One");

            Assert.Multiple(() =>
            {
                Assert.That(RegistryPath.Exists(this.path + @"\Source/One"), Is.False);
                Assert.That(RegistryPath.Exists(this.path), Is.True);
            });
        }

        [Test]
        public void MoveKeepsValuesAsTheyAre()
        {
            using (var source = RegistryPath.Open(this.path, true)!)
            using (var target = RegistryPath.Create(this.path + @"\Target"))
                source.MoveSubKey("Source/One", target);

            using var moved = RegistryPath.Open(this.path + @"\Target\Source/One\Child")!;

            Assert.Multiple(() =>
            {
                Assert.That(moved.GetValue("Folder", null, RegistryValueOptions.DoNotExpandEnvironmentNames), Is.EqualTo("%TEMP%"));
                Assert.That(moved.GetValueKind("Folder"), Is.EqualTo(RegistryValueKind.ExpandString));
                Assert.That(moved.GetText(null), Is.EqualTo("Default"));
                Assert.That(RegistryPath.Exists(this.path + @"\Source/One"), Is.False);
            });
        }

        [Test]
        public void TextEndsAtTheFirstZero()
        {
            using var key = RegistryPath.Create(this.path);
            key.SetValue("Broken", "Contoso\0garbage");

            Assert.Multiple(() =>
            {
                Assert.That(key.GetText("Broken"), Is.EqualTo("Contoso"));
                Assert.That(key.GetText("Missing"), Is.Null);
            });
        }

        [Test]
        public void ExportWritesExistingKeysToOneFile()
        {
            var file = Path.GetTempFileName();

            try
            {
                var isWritten = RegistryFile.Export(file, [this.path + @"\Missing", this.path + @"\Source/One", this.path + @"\Source/One\Child"]);
                var text = File.ReadAllText(file);

                Assert.Multiple(() =>
                {
                    Assert.That(isWritten, Is.True);
                    Assert.That(text, Does.StartWith("Windows Registry Editor Version 5.00"));
                    Assert.That(text.Split("Windows Registry Editor"), Has.Length.EqualTo(2), "one header");
                    Assert.That(text.Split($@"[{this.path}\Source/One\Child]"), Has.Length.EqualTo(3), "in both keys");
                });
            }
            finally
            {
                File.Delete(file);
            }
        }

        [Test]
        public void ExportOfNothingWritesNoFile()
        {
            var file = Path.Combine(Path.GetTempPath(), this.name + ".reg");

            Assert.Multiple(() =>
            {
                Assert.That(RegistryFile.Export(file, [this.path + @"\Missing"]), Is.False);
                Assert.That(File.Exists(file), Is.False);
            });
        }
    }
}
