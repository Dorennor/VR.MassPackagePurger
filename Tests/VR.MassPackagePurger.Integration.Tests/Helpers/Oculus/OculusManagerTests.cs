using System.Reflection;

using VR.MassPackagePurger.Helpers.Oculus;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Oculus
{
    /// <summary>
    /// Oculus libraries, manifests and app removal on a fake library in a temp folder with a fake environment.
    /// </summary>
    public class OculusManagerTests
    {
        private string root = string.Empty;

        private string library = string.Empty;

        private FakeOculusEnvironment environment = null!;

        private List<Exception> errors = null!;

        [SetUp]
        public void CreateLibrary()
        {
            this.root = Path.Combine(Path.GetTempPath(), "MppOculus_" + Guid.NewGuid().ToString("N"));
            this.library = Directory.CreateDirectory(Path.Combine(this.root, "Oculus Apps")).FullName;
            Directory.CreateDirectory(Path.Combine(this.library, "Manifests"));
            Directory.CreateDirectory(Path.Combine(this.library, "Software"));
            this.environment = new FakeOculusEnvironment();
            this.environment.LibraryPaths.Add(this.library);
            this.errors = [];
        }

        [TearDown]
        public void DeleteLibrary()
        {
            Directory.Delete(this.root, true);
        }

        [Test]
        public void AppFromItsManifest()
        {
            this.AddApp("contoso-space-game", """{ "canonicalName": "contoso-space-game", "version": "1.2.3", "isCore": false, "launchFile": "Game.exe" }""");

            var app = this.Query().Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.CanonicalName, Is.EqualTo("contoso-space-game"));
                Assert.That(app.Version, Is.EqualTo("1.2.3"));
                Assert.That(app.IsCore, Is.False);
                Assert.That(app.InstallLocation, Is.EqualTo(Path.Combine(this.library, "Software", "contoso-space-game")).IgnoreCase);
                Assert.That(app.LaunchFile, Is.EqualTo(Path.Combine(this.library, "Software", "contoso-space-game", "Game.exe")).IgnoreCase);
            });
        }

        [Test]
        public void ValuesReadAsNewtonsoftGaveThem()
        {
            // Numbers as written, booleans as true / false, a missing launch file as none.
            this.AddApp("oculus-runtime-core", """{ "canonicalName": "oculus-runtime-core", "version": 42, "isCore": true }""");

            var app = this.Query().Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.Version, Is.EqualTo("42"));
                Assert.That(app.IsCore, Is.True);
                Assert.That(app.LaunchFile, Is.Null);
            });
        }

        [Test]
        public void ManifestWithoutInstalledFolderIsSkipped()
        {
            this.AddApp("contoso-space-game", """{ "canonicalName": "contoso-space-game" }""", withFolder: false);

            Assert.That(this.Query(), Is.Empty);
        }

        [TestCase("""{ "canonicalName": "   " }""")]
        [TestCase("""{ "version": "1" }""")]
        [TestCase("""[ 1, 2 ]""")]
        public void ManifestWithoutNameIsSkipped(string json)
        {
            this.AddApp("contoso-space-game", json);

            Assert.Multiple(() =>
            {
                Assert.That(this.Query(), Is.Empty);
                Assert.That(this.errors, Is.Empty);
            });
        }

        [Test]
        public void BrokenManifestIsReportedAndTheOthersStillListed()
        {
            // BCU let the JSON error escape and the whole list failed.
            File.WriteAllText(Path.Combine(this.library, "Manifests", "broken.json"), "{ not json");
            this.AddApp("contoso-space-game", """{ "canonicalName": "contoso-space-game" }""");

            Assert.Multiple(() =>
            {
                Assert.That(this.Query().Select(app => app.CanonicalName), Is.EqualTo((string[])["contoso-space-game"]));
                Assert.That(this.errors, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void CommentsAndTrailingCommasAreAcceptedAsInBcu()
        {
            this.AddApp("contoso-space-game", """{ /* note */ "canonicalName": "contoso-space-game", }""");

            Assert.That(this.Query(), Has.Count.EqualTo(1));
            Assert.That(this.errors, Is.Empty);
        }

        [Test]
        public void OnlyJsonFilesAreManifests()
        {
            File.WriteAllText(Path.Combine(this.library, "Manifests", "contoso-space-game.txt"), """{ "canonicalName": "contoso-space-game" }""");
            Directory.CreateDirectory(Path.Combine(this.library, "Software", "contoso-space-game"));

            Assert.That(this.Query(), Is.Empty);
        }

        [Test]
        public void LibrariesAreResolvedAndListedOnce()
        {
            var volumeId = @"\\?\Volume{00000000-0000-0000-0000-000000000001}";
            this.environment.Volumes[volumeId] = Path.GetPathRoot(this.root)!.TrimEnd('\\');
            this.environment.LibraryPaths.Add("  " + this.library.ToUpperInvariant() + "  ");
            this.environment.LibraryPaths.Add(volumeId + this.library[2..]);
            this.environment.LibraryPaths.Add(Path.Combine(this.root, "Gone"));

            var manager = new OculusManager(this.environment, TextWriter.Null);

            // BCU listed the volume-id one again: its drive letter came back upper case after the path was lowered.
            Assert.That(manager.LibraryLocations, Has.Count.EqualTo(1));
            Assert.That(manager.LibraryLocations[0], Is.EqualTo(this.library).IgnoreCase);
        }

        [Test]
        public void RemoveDeletesTheAppAndRestartsOculus()
        {
            this.AddApp("contoso-space-game", """{ "canonicalName": "contoso-space-game" }""");
            File.WriteAllText(Path.Combine(this.library, "Manifests", "contoso-space-game_assets.json"), "{}");
            this.AddApp("contoso-racing", """{ "canonicalName": "contoso-racing" }""");
            using var output = new StringWriter();

            new OculusManager(this.environment, output).RemoveApp("CONTOSO-SPACE-GAME", this.errors.Add);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(Path.Combine(this.library, "Software", "contoso-space-game")), Is.False);
                Assert.That(File.Exists(Path.Combine(this.library, "Manifests", "contoso-space-game.json")), Is.False);
                Assert.That(File.Exists(Path.Combine(this.library, "Manifests", "contoso-space-game_assets.json")), Is.False);
                Assert.That(Directory.Exists(Path.Combine(this.library, "Software", "contoso-racing")), Is.True);
                Assert.That(File.Exists(Path.Combine(this.library, "Manifests", "contoso-racing.json")), Is.True);
                Assert.That(this.environment.ClientCloses, Is.EqualTo(1));
                Assert.That(this.environment.ServiceRestarts, Is.EqualTo(1));
                Assert.That(output.ToString(), Does.EndWith("Finished" + Environment.NewLine));
            });
        }

        [Test]
        public void AppWhoseNameContainsTheRemovedOneStays()
        {
            // BCU deleted every *name* match in the library, so "contoso-space-extra" went with "contoso-space".
            var removed = this.AddApp("contoso-space", """{ "canonicalName": "contoso-space" }""");
            var other = this.AddApp("contoso-space-extra", """{ "canonicalName": "contoso-space-extra" }""");
            var sharedName = Path.Combine(other, "contoso-space.dat");
            File.WriteAllText(sharedName, "x");
            var ownAssets = Directory.CreateDirectory(Path.Combine(this.library, "Software", "StoreAssets", "contoso-space_assets")).FullName;

            new OculusManager(this.environment, TextWriter.Null).RemoveApp("contoso-space", this.errors.Add);

            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(removed), Is.False);
                Assert.That(Directory.Exists(ownAssets), Is.False);
                Assert.That(File.Exists(sharedName), Is.True);
                Assert.That(File.Exists(Path.Combine(this.library, "Manifests", "contoso-space-extra.json")), Is.True);
            });
        }

        [Test]
        public void MatchInsideADeletedFolderDoesNotStopTheRemoval()
        {
            var folder = this.AddApp("contoso-space-game", """{ "canonicalName": "contoso-space-game" }""");
            Directory.CreateDirectory(Path.Combine(folder, "contoso-space-game-data"));
            File.WriteAllText(Path.Combine(folder, "contoso-space-game.cfg"), "x");

            new OculusManager(this.environment, TextWriter.Null).RemoveApp("contoso-space-game", this.errors.Add);

            Assert.That(Directory.Exists(folder), Is.False);
        }

        [Test]
        public void UnknownAppDeletesNothing()
        {
            var folder = this.AddApp("contoso-space-game", """{ "canonicalName": "contoso-space-game" }""");

            Assert.Throws<InvalidOperationException>(() => new OculusManager(this.environment, TextWriter.Null).RemoveApp("contoso", this.errors.Add));
            Assert.Multiple(() =>
            {
                Assert.That(Directory.Exists(folder), Is.True);
                Assert.That(this.environment.ClientCloses, Is.Zero);
            });
        }

        [Test]
        public void PrintedPropertiesKeepTheirNamesAndOrder()
        {
            // OculusHelper.exe prints these by reflection and the core's OculusFactory reads them by name.
            var names = typeof(OculusApp).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(property => property.Name);

            Assert.That(names, Is.EqualTo((string[])["CanonicalName", "Version", "IsCore", "InstallLocation", "LaunchFile"]));
        }

        private string AddApp(string name, string json, bool withFolder = true)
        {
            File.WriteAllText(Path.Combine(this.library, "Manifests", name + ".json"), json);
            var folder = Path.Combine(this.library, "Software", name);

            if (withFolder)
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "Game.exe"), "MZ");
            }

            return folder;
        }

        private IReadOnlyList<OculusApp> Query()
        {
            return new OculusManager(this.environment, TextWriter.Null).QueryApps(this.errors.Add);
        }
    }
}
