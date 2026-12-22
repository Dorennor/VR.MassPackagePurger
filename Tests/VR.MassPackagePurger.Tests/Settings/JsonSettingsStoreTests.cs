using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Settings;

namespace VR.MassPackagePurger.Tests.Settings
{
    public class JsonSettingsStoreTests
    {
        private string directory = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Path.Combine(Path.GetTempPath(), "VR.MassPackagePurger.Tests", Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(this.directory))
                Directory.Delete(this.directory, true);
        }

        [Test]
        public void MissingFileGivesDefaults()
        {
            var settings = new JsonSettingsStore(new AppPaths(this.directory)).Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.Theme, Is.EqualTo(AppTheme.System));
                Assert.That(settings.Window.IsMaximized, Is.True);
                Assert.That(settings.Filters.HiddenSources, Is.Empty);
            });
        }

        [Test]
        public void SaveAndLoadRoundTrip()
        {
            var store = new JsonSettingsStore(new AppPaths(this.directory));
            var settings = store.Load();
            settings.Theme = AppTheme.Light;
            settings.Window.IsMaximized = false;
            settings.Window.Width = 1000;
            settings.Filters.HiddenSources.Add(AppSource.Store);
            settings.Filters.Size = SizeFilter.Over1Gb;
            settings.ProtectedPaths.Add(@"D:\Vortex");

            store.Save(settings);
            var loaded = store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(loaded.Theme, Is.EqualTo(AppTheme.Light));
                Assert.That(loaded.Window.IsMaximized, Is.False);
                Assert.That(loaded.Window.Width, Is.EqualTo(1000));
                Assert.That(loaded.Filters.HiddenSources, Is.EqualTo((AppSource[])[AppSource.Store]));
                Assert.That(loaded.Filters.Size, Is.EqualTo(SizeFilter.Over1Gb));
                Assert.That(loaded.ProtectedPaths, Is.EqualTo((string[])[@"D:\Vortex"]));
            });
        }

        [Test]
        public void OldOnOffLeftoverSettingsBecomeNever()
        {
            var paths = new AppPaths(this.directory);
            Directory.CreateDirectory(this.directory);
            File.WriteAllText(paths.SettingsFilePath, """{ "Leftovers": { "SearchAfterUninstall": false, "BackupRegistry": false } }""");

            var settings = new JsonSettingsStore(paths).Load();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(settings.Leftovers.SearchAfter, Is.EqualTo(AskMode.Never));
                Assert.That(settings.Leftovers.RegistryBackup, Is.EqualTo(AskMode.Never));
                Assert.That(settings.Leftovers.SearchAfterUninstall, Is.Null);
            }
        }

        [Test]
        public void BrokenFileGivesDefaults()
        {
            var paths = new AppPaths(this.directory);
            Directory.CreateDirectory(this.directory);
            File.WriteAllText(paths.SettingsFilePath, "{ not json");

            var settings = new JsonSettingsStore(paths).Load();

            Assert.That(settings.Theme, Is.EqualTo(AppTheme.System));
        }
    }
}