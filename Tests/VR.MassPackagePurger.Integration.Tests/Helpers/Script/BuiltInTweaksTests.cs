using System.Globalization;


using Microsoft.Win32;

using VR.MassPackagePurger.Helpers.Script;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Script
{
    /// <summary>
    /// Each built-in tweak on an in-memory registry: when it counts as on and what turning it off writes.
    /// </summary>
    public class BuiltInTweaksTests
    {
        private const string ContentDelivery = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";

        private const string ThisPc = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\";

        private const string ThisPc32 = @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Explorer\MyComputer\NameSpace\";

        private FakeTweakRegistry registry = null!;

        [SetUp]
        public void CreateRegistry()
        {
            this.registry = new FakeTweakRegistry();
        }

        [Test]
        public void IdsAreTheOnesBcuComputedFromTheNames()
        {
            // Ratings and saved uninstall commands use the id: the name without spaces and special characters.
            Assert.Multiple(() =>
            {
                foreach (var tweak in BuiltInTweaks.Create())
                    Assert.That(tweak.Id, Is.EqualTo("Tweak-" + ToId(tweak.DisplayName)), tweak.DisplayName);
            });
        }

        [Test]
        public void ListAndOrderAreBcus()
        {
            Assert.That(BuiltInTweaks.Create().Select(tweak => tweak.DisplayName), Is.EqualTo((string[])
            [
                "Easy Access Keyboard Shortcuts",
                "Subscribed content (Auto-install suggested apps)",
                "Decreased Wallpaper quality (high compression)",
                "Mouse Acceleration",
                "Showing Desktop under This PC",
                "Showing Documents under This PC",
                "Showing Downloads under This PC",
                "Showing Music under This PC",
                "Showing Pictures under This PC",
                "Showing Videos under This PC",
                "Showing 3D Objects under This PC",
            ]));
        }

        [Test]
        public void EasyAccessIsOnUnlessAllThreeFlagsAreOff()
        {
            var tweak = Find("Tweak-EasyAccessKeyboardShortcuts");
            var sticky = this.registry.AddKey(RegistryHive.CurrentUser, @"Control Panel\Accessibility\StickyKeys");
            var response = this.registry.AddKey(RegistryHive.CurrentUser, @"Control Panel\Accessibility\Keyboard Response");
            var toggle = this.registry.AddKey(RegistryHive.CurrentUser, @"Control Panel\Accessibility\ToggleKeys");
            sticky["Flags"] = "510";
            response["Flags"] = "126";
            toggle["Flags"] = "62";

            Assert.That(tweak.IsPresent(this.registry), Is.True);

            tweak.Remove(this.registry, TextWriter.Null);

            Assert.Multiple(() =>
            {
                Assert.That(sticky["Flags"], Is.EqualTo("506"));
                Assert.That(response["Flags"], Is.EqualTo("122"));
                Assert.That(toggle["Flags"], Is.EqualTo("58"));
                Assert.That(tweak.IsPresent(this.registry), Is.False);
            });
        }

        [Test]
        public void SubscribedContentNeedsTheKeyAndIsOnUnlessZero()
        {
            var tweak = Find("Tweak-SubscribedContentAutoInstallSuggestedApps");

            Assert.That(tweak.IsPresent(this.registry), Is.False, "no ContentDeliveryManager");

            var values = this.registry.AddKey(RegistryHive.CurrentUser, ContentDelivery);

            Assert.That(tweak.IsPresent(this.registry), Is.True, "value missing means on");

            values["SubscribedContentEnabled"] = 0;

            Assert.That(tweak.IsPresent(this.registry), Is.False);
        }

        [Test]
        public void SubscribedContentRemovalTurnsEverythingOffAndSetsExistingPolicies()
        {
            var tweak = Find("Tweak-SubscribedContentAutoInstallSuggestedApps");
            var values = this.registry.AddKey(RegistryHive.CurrentUser, ContentDelivery);
            var store = this.registry.AddKey(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\WindowsStore");
            using var output = new StringWriter();

            tweak.Remove(this.registry, output);

            Assert.Multiple(() =>
            {
                Assert.That(values, Has.Count.EqualTo(13));
                Assert.That(values.Values, Is.All.EqualTo(0));
                Assert.That(values.ContainsKey("SubscribedContent-338393Enabled"), Is.True);
                Assert.That(store["AutoDownload"], Is.EqualTo(2));
                Assert.That(this.registry.KeyExists(RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\CloudContent"), Is.False, "missing policy key is not created");
                Assert.That(output.ToString(), Does.Contain("Disabling automatic downloading"));
            });
        }

        [TestCase(null, true)]
        [TestCase(75, true)]
        [TestCase(100, false)]
        public void WallpaperQuality(int? quality, bool present)
        {
            var tweak = Find("Tweak-DecreasedWallpaperQualityHighCompression");
            var desktop = this.registry.AddKey(RegistryHive.CurrentUser, @"Control Panel\Desktop");

            if (quality is not null)
                desktop["JPEGImportQuality"] = quality.Value;

            Assert.That(tweak.IsPresent(this.registry), Is.EqualTo(present));

            tweak.Remove(this.registry, TextWriter.Null);

            Assert.That(desktop["JPEGImportQuality"], Is.EqualTo(100));
        }

        [Test]
        public void WallpaperQualityOfTheWrongTypeFailsTheCheck()
        {
            // BCU cast it to int; a string there throws and the tweak is left out of the list (TweakManagerTests).
            this.registry.AddKey(RegistryHive.CurrentUser, @"Control Panel\Desktop")["JPEGImportQuality"] = "75";

            Assert.Throws<InvalidCastException>(() => Find("Tweak-DecreasedWallpaperQualityHighCompression").IsPresent(this.registry));
        }

        [Test]
        public void MouseAccelerationIsOnWhenSpeedIsOne()
        {
            var tweak = Find("Tweak-MouseAcceleration");
            var mouse = this.registry.AddKey(RegistryHive.CurrentUser, @"Control Panel\Mouse");

            Assert.That(tweak.IsPresent(this.registry), Is.False);

            mouse["MouseSpeed"] = "1";
            mouse["MouseThreshold1"] = "6";

            Assert.That(tweak.IsPresent(this.registry), Is.True);

            tweak.Remove(this.registry, TextWriter.Null);

            Assert.Multiple(() =>
            {
                Assert.That(mouse["MouseSensitivity"], Is.EqualTo("10"));
                Assert.That(mouse["MouseSpeed"], Is.EqualTo("0"));
                Assert.That(mouse["MouseThreshold1"], Is.EqualTo("0"));
                Assert.That(mouse["MouseThreshold2"], Is.EqualTo("0"));
            });
        }

        [Test]
        public void ThisPcFolderDeletesBothKeysInBothViews()
        {
            var tweak = Find("Tweak-ShowingDocumentsUnderThisPC");
            this.registry.AddKey(RegistryHive.LocalMachine, ThisPc + "{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}");

            Assert.That(tweak.IsPresent(this.registry), Is.True);

            tweak.Remove(this.registry, TextWriter.Null);

            Assert.That(this.registry.Deleted, Is.EqualTo((string[])
            [
                "LocalMachine\\" + ThisPc + "{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}",
                "LocalMachine\\" + ThisPc + "{d3162b92-9365-467a-956b-92703aca08af}",
                "LocalMachine\\" + ThisPc32 + "{A8CDFF1C-4878-43be-B5FD-F8091C1C60D0}",
                "LocalMachine\\" + ThisPc32 + "{d3162b92-9365-467a-956b-92703aca08af}",
            ]));
            Assert.That(tweak.IsPresent(this.registry), Is.False);
        }

        [TestCase("Tweak-ShowingDesktopUnderThisPC", "{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}", 2)]
        [TestCase("Tweak-ShowingDownloadsUnderThisPC", "{374DE290-123F-4565-9164-39C4925E467B}", 4)]
        [TestCase("Tweak-ShowingMusicUnderThisPC", "{1CF1260C-4DD0-4ebb-811F-33C572699FDE}", 4)]
        [TestCase("Tweak-ShowingPicturesUnderThisPC", "{3ADD1653-EB32-4cb0-BBD7-DFA0ABB5ACCA}", 4)]
        [TestCase("Tweak-ShowingVideosUnderThisPC", "{A0953C92-50DC-43bf-BE83-3742FED03C9C}", 4)]
        [TestCase("Tweak-Showing3DObjectsUnderThisPC", "{0DB7E03F-FC29-4DC6-9020-FF41B59E513A}", 2)]
        public void ThisPcFolders(string id, string presentKey, int deletes)
        {
            var tweak = Find(id);
            this.registry.AddKey(RegistryHive.LocalMachine, ThisPc + presentKey);

            Assert.That(tweak.IsPresent(this.registry), Is.True);

            tweak.Remove(this.registry, TextWriter.Null);

            Assert.Multiple(() =>
            {
                Assert.That(tweak.IsPresent(this.registry), Is.False);
                Assert.That(this.registry.Deleted, Has.Count.EqualTo(deletes));
                Assert.That(this.registry.Deleted, Has.All.StartsWith("LocalMachine\\SOFTWARE\\"));
            });
        }

        private static Tweak Find(string id)
        {
            return BuiltInTweaks.Create().Single(tweak => tweak.Id == id);
        }

        private static string ToId(string name)
        {
            var words = CultureInfo.GetCultureInfo("en-US").TextInfo.ToTitleCase(name).Split(' ');

            return string.Concat(string.Concat(words).Where(character => char.IsLetterOrDigit(character) || character == '_'));
        }
    }
}
