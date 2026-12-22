using Microsoft.Win32;

using VR.MassPackagePurger.Helpers.Script;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Script
{
    /// <summary>
    /// The real registry adapter, only under an own temporary key in HKCU\Software that is deleted afterwards.
    /// </summary>
    public class TweakRegistryTests
    {
        private string keyPath = string.Empty;

        [SetUp]
        public void CreateKey()
        {
            this.keyPath = @"Software\VR.MassPackagePurger.Tests\" + Guid.NewGuid().ToString("N");
            Registry.CurrentUser.CreateSubKey(this.keyPath).Dispose();
        }

        [TearDown]
        public void DeleteKey()
        {
            Registry.CurrentUser.DeleteSubKeyTree(this.keyPath, false);

            using var parent = Registry.CurrentUser.OpenSubKey(@"Software\VR.MassPackagePurger.Tests", true);

            if (parent is not null && parent.SubKeyCount == 0 && parent.ValueCount == 0)
                Registry.CurrentUser.DeleteSubKey(@"Software\VR.MassPackagePurger.Tests", false);
        }

        [Test]
        public void SetValueWritesToAnExistingKey()
        {
            // BCU opened keys read-only here, so the write threw.
            var registry = new TweakRegistry();

            Assert.Multiple(() =>
            {
                Assert.That(registry.SetValue(RegistryHive.CurrentUser, this.keyPath, "Flags", "506", RegistryValueKind.String), Is.True);
                Assert.That(registry.GetValue(RegistryHive.CurrentUser, this.keyPath, "Flags", null), Is.EqualTo("506"));
                Assert.That(registry.SetValue(RegistryHive.CurrentUser, this.keyPath, "Quality", 100, RegistryValueKind.DWord), Is.True);
                Assert.That(registry.GetValue(RegistryHive.CurrentUser, this.keyPath, "Quality", 0), Is.EqualTo(100));
            });
        }

        [Test]
        public void MissingKeyIsNotCreated()
        {
            var registry = new TweakRegistry();
            var missing = this.keyPath + @"\Missing";

            Assert.Multiple(() =>
            {
                Assert.That(registry.SetValue(RegistryHive.CurrentUser, missing, "Flags", "1", RegistryValueKind.String), Is.False);
                Assert.That(registry.KeyExists(RegistryHive.CurrentUser, missing), Is.False);
                Assert.That(registry.GetValue(RegistryHive.CurrentUser, missing, "Flags", "default"), Is.Null);
            });
        }

        [Test]
        public void MissingValueGivesTheDefault()
        {
            Assert.That(new TweakRegistry().GetValue(RegistryHive.CurrentUser, this.keyPath, "Nothing", 1), Is.EqualTo(1));
        }

        [Test]
        public void DeleteKeyRemovesItAndToleratesMissing()
        {
            var registry = new TweakRegistry();
            var child = this.keyPath + @"\Child";
            Registry.CurrentUser.CreateSubKey(child).Dispose();

            registry.DeleteKey(RegistryHive.CurrentUser, child);

            Assert.Multiple(() =>
            {
                Assert.That(registry.KeyExists(RegistryHive.CurrentUser, child), Is.False);
                Assert.DoesNotThrow(() => registry.DeleteKey(RegistryHive.CurrentUser, child));
            });
        }
    }
}