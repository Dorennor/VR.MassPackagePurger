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

            Assert.Multiple(() =>
            {
                Assert.That(settings.Theme, Is.EqualTo(AppTheme.System));
                Assert.That(File.ReadAllText(paths.OldSettingsFilePath), Is.EqualTo("{ not json"));
            });
        }

        [TestCase("""{ "Theme": "Neon", """)]
        [TestCase("""{ "Accent": 1.5, """)]
        [TestCase("""{ "SetupDone": "maybe", """)]
        [TestCase("""{ "Window": { "Width": "wide", "FilterPaneWidth": 300 }, """)]
        [TestCase("""{ "Window": [], """)]
        [TestCase("""{ "Interface": { "ShowTreemap": null, "DoubleClick": "Explode" }, """)]
        [TestCase("""{ "Columns": [ { "Key": "Name" }, { "Key": "Size", "Width": "x" }, 7 ], """)]
        [TestCase("""{ "Notes": { "HKLM\\App.x64 [1]": 5, "Good": "note" }, """)]
        public void OneBadValueLosesOnlyItself(string start)
        {
            var paths = new AppPaths(this.directory);
            Directory.CreateDirectory(this.directory);
            var json = start + """ "Language": "Ukrainian", "ProtectedPaths": [ "D:\\Vortex" ], "Scan": { "Steam": false } }""";
            File.WriteAllText(paths.SettingsFilePath, json);

            var settings = new JsonSettingsStore(paths).Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.Language, Is.EqualTo(AppLanguage.Ukrainian));
                Assert.That(settings.ProtectedPaths, Is.EqualTo((string[])[@"D:\Vortex"]));
                Assert.That(settings.Scan.Steam, Is.False);
                Assert.That(settings.Theme, Is.EqualTo(AppTheme.System));
                Assert.That(File.ReadAllText(paths.OldSettingsFilePath), Is.EqualTo(json));
            });
        }

        [TestCase("""{ "Interface": { "ShowTreemap": false, "TreemapHeight": 140 } }""", true, InterfaceSettings.DefaultTreemapHeight)]
        [TestCase("""{ "Interface": { "ShowTreemap": false, "TreemapHeight": 200 } }""", true, 200)]
        [TestCase("""{ "Interface": { "ShowTreemap": false, "TreemapHeight": 140, "HasTreemapDefaults": true } }""", false, 140)]
        public void OldFilesGetTheTreemapOnce(string json, bool isShown, double height)
        {
            var paths = new AppPaths(this.directory);
            Directory.CreateDirectory(this.directory);
            File.WriteAllText(paths.SettingsFilePath, json);

            var settings = new JsonSettingsStore(paths).Load().Interface;

            Assert.Multiple(() =>
            {
                Assert.That(settings.ShowTreemap, Is.EqualTo(isShown));
                Assert.That(settings.TreemapHeight, Is.EqualTo(height));
            });
        }

        [Test]
        public void NeighboursOfABadValueStay()
        {
            var paths = new AppPaths(this.directory);
            Directory.CreateDirectory(this.directory);
            File.WriteAllText(paths.SettingsFilePath, """
                {
                  "Window": { "Width": "wide", "FilterPaneWidth": 300 },
                  "Columns": [ { "Key": "Name", "Width": 111 }, { "Key": "Size", "Width": "x", "IsVisible": false }, 7 ],
                  "Notes": { "HKLM\\App.x64 [1]": 5, "Good": "note" },
                  "Filters": { "HiddenSources": [ "Steam", "Gone" ] }
                }
                """);

            var settings = new JsonSettingsStore(paths).Load();

            Assert.Multiple(() =>
            {
                Assert.That(settings.Window.Width, Is.Null);
                Assert.That(settings.Window.FilterPaneWidth, Is.EqualTo(300));
                Assert.That(settings.Columns.Select(column => (column.Key, column.Width, column.IsVisible)),
                    Is.EqualTo(((string, double?, bool)[])[("Name", 111, true), ("Size", null, false)]));
                Assert.That(settings.Notes, Is.EqualTo(new Dictionary<string, string> { ["Good"] = "note" }));
                Assert.That(settings.Filters.HiddenSources, Is.EqualTo((AppSource[])[AppSource.Steam]));
            });
        }

        [Test]
        public void GoodFileIsNotCopied()
        {
            var paths = new AppPaths(this.directory);
            var store = new JsonSettingsStore(paths);
            store.Save(new AppSettings());
            store.Load();
            store.Save(new AppSettings());

            Assert.That(File.Exists(paths.OldSettingsFilePath), Is.False);
        }

        [Test]
        public void FileInUseIsKeptBeforeTheNextSave()
        {
            var paths = new AppPaths(this.directory);
            Directory.CreateDirectory(this.directory);
            const string json = """{ "Theme": "Dark" }""";
            File.WriteAllText(paths.SettingsFilePath, json);
            var store = new JsonSettingsStore(paths);

            using (File.Open(paths.SettingsFilePath, FileMode.Open, FileAccess.Read, FileShare.None))
                store.Load();

            store.Save(new AppSettings());

            Assert.That(File.ReadAllText(paths.OldSettingsFilePath), Is.EqualTo(json));
        }
    }
}