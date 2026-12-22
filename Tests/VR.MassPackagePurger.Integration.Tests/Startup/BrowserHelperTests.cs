using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.BrowserHelpers;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    public class BrowserHelperTests
    {
        private const string ClassId = "{11111111-2222-3333-4444-555555555555}";

        private StartupTestPlace place = null!;
        private BrowserHelperSource source = null!;

        [SetUp]
        public void SetUp()
        {
            this.place = new StartupTestPlace();
            var location = new BrowserHelperLocation("Test", this.place.KeyName("Helpers"), [this.place.KeyName("Classes32"), this.place.KeyName("Classes")]);
            this.source = new([location], NullLogger<BrowserHelperSource>.Instance);
        }

        [TearDown]
        public void TearDown()
        {
            this.place.Dispose();
        }

        [Test]
        public void ReadingCreatesNoKeys()
        {
            Assert.Multiple(() =>
            {
                Assert.That(this.source.Read(), Is.Empty);
                Assert.That(this.place.Key.SubKeyCount, Is.Zero);
            });
        }

        [Test]
        public void SwitchesOffAndOnAndDeletes()
        {
            this.AddHelper();
            var entry = this.source.Read().Single();
            entry.SetEnabled(false);
            var off = this.source.Read().Single();
            entry.Refresh();
            var stateWhenOff = (off.IsEnabled, entry.IsEnabled, off.Exists());
            off.SetEnabled(true);
            var on = this.source.Read().Single();
            on.Delete();

            Assert.Multiple(() =>
            {
                Assert.That(entry.Kind, Is.EqualTo(StartupKind.BrowserHelper));
                Assert.That(entry.Name, Is.EqualTo("Test helper"));
                Assert.That(entry.CommandFilePath, Is.EqualTo(@"C:\Missing\helper.dll"));
                Assert.That(stateWhenOff, Is.EqualTo((false, false, true)));
                Assert.That(on.IsEnabled, Is.True);
                Assert.That(on.Exists(), Is.False);
                Assert.That(this.source.Read(), Is.Empty);
            });
        }

        private void AddHelper()
        {
            this.place.Key.CreateSubKey($@"Helpers\{ClassId}\Settings").Dispose();
            this.place.SetValue($@"Classes\{ClassId}", string.Empty, "Test helper");
            this.place.SetValue($@"Classes\{ClassId}\InProcServer32", string.Empty, @"C:\Missing\helper.dll");
        }
    }
}
