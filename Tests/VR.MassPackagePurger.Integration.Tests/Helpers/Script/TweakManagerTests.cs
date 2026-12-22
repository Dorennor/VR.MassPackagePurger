using Microsoft.Win32;

using VR.MassPackagePurger.Helpers.Script;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Script
{
    /// <summary>
    /// Turning off tweaks through the manager, with test tweaks on an in-memory registry.
    /// </summary>
    public class TweakManagerTests
    {
        private FakeTweakRegistry registry = null!;

        private List<string> removed = null!;

        [SetUp]
        public void CreateRegistry()
        {
            this.registry = new FakeTweakRegistry();
            this.removed = [];
        }

        [Test]
        public void UninstallRunsOnlyThatTweak()
        {
            using var output = new StringWriter();

            new TweakManager(this.registry, output, [this.Tweak("Tweak-A", true), this.Tweak("Tweak-B", true)]).Uninstall("Tweak-B");

            Assert.Multiple(() =>
            {
                Assert.That(this.removed, Is.EqualTo((string[])["Tweak-B"]));
                Assert.That(output.ToString(), Does.StartWith("Uninstalling Tweak-B"));
            });
        }

        [Test]
        public void IdIsCaseSensitiveAndUnknownChangesNothing()
        {
            var manager = this.Manager(this.Tweak("Tweak-A", true));

            Assert.Throws<ArgumentException>(() => manager.Uninstall("tweak-a"));
            Assert.That(this.removed, Is.Empty);
        }

        [Test]
        public void BuiltInListOnAnEmptyRegistry()
        {
            // Nothing exists: only Easy Access counts as on (its flags differ from the "off" values when missing).
            var present = BuiltInTweaks.Create().Where(tweak => tweak.IsPresent(this.registry)).Select(tweak => tweak.Id);

            Assert.That(present, Is.EqualTo((string[])["Tweak-EasyAccessKeyboardShortcuts"]));
        }

        [Test]
        public void BuiltInEasyAccessRemovalOnAnEmptyRegistryCreatesNothing()
        {
            new TweakManager(this.registry, TextWriter.Null, BuiltInTweaks.Create()).Uninstall("Tweak-EasyAccessKeyboardShortcuts");

            Assert.That(this.registry.KeyExists(RegistryHive.CurrentUser, @"Control Panel\Accessibility\StickyKeys"), Is.False);
        }

        private Tweak Tweak(string id, bool present)
        {
            return new Tweak(id, "Name of " + id, "Contoso", _ => present, (_, _) => this.removed.Add(id));
        }

        private TweakManager Manager(params Tweak[] tweaks)
        {
            return new TweakManager(this.registry, TextWriter.Null, tweaks);
        }
    }
}
