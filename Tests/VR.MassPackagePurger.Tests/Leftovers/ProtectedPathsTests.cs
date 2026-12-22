using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Leftovers;

namespace VR.MassPackagePurger.Tests.Leftovers
{
    public class ProtectedPathsTests
    {
        private string root = string.Empty;

        [SetUp]
        public void SetUp()
        {
            this.root = Path.Combine(Path.GetTempPath(), "VR.MassPackagePurger.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(this.root);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(this.root, true);
        }

        [Test]
        public void ProtectsWindowsFoldersInProgramFiles()
        {
            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var paths = this.Create();

            Assert.Multiple(() =>
            {
                Assert.That(paths.IsProtected(Path.Combine(programFiles, "ModifiableWindowsApps"), out _), Is.True);
                Assert.That(paths.IsProtected(Path.Combine(programFiles, "WindowsPowerShell", "Scripts"), out _), Is.True);
                Assert.That(paths.IsProtected(Path.Combine(programFiles, "Some Removed App"), out _), Is.False);
            });
        }

        [Test]
        public void ProtectsFoldersInsideVortexStaging()
        {
            var staging = this.CreateFolder("Vortex Mods", "fallout4");
            File.WriteAllText(Path.Combine(staging, "__vortex_staging_folder"), string.Empty);
            var mod = this.CreateFolder("Vortex Mods", "fallout4", "Some Mod");

            var paths = this.Create();

            Assert.That(paths.IsProtected(mod, out var reason), Is.True);
            Assert.That(reason, Does.Contain("Vortex"));
        }

        [Test]
        public void ProtectsVortexDeploymentFolder()
        {
            var deployment = this.CreateFolder("Game", "mods");
            File.WriteAllText(Path.Combine(deployment, "vortex.deployment.json"), "{}");

            Assert.That(this.Create().IsProtected(deployment, out _), Is.True);
        }

        [Test]
        public void ProtectsParentOfProtectedFolder()
        {
            var userPath = this.CreateFolder("Data", "Keep");
            var paths = this.Create(userPath);

            // Deleting the parent would delete the protected folder too.
            Assert.That(paths.IsProtected(Path.Combine(this.root, "Data"), out _), Is.True);
            Assert.That(paths.IsProtected(Path.Combine(userPath, "inner"), out _), Is.True);
        }

        [Test]
        public void SiblingWithSamePrefixIsNotProtected()
        {
            var userPath = this.CreateFolder("Data", "Keep");
            var sibling = this.CreateFolder("Data", "KeepNot");

            Assert.That(this.Create(userPath).IsProtected(sibling, out _), Is.False);
        }

        [Test]
        public void OrdinaryFolderIsNotProtected()
        {
            var folder = this.CreateFolder("AppData", "LocalLow", "semiwork", "Repo");

            Assert.That(this.Create().IsProtected(folder, out _), Is.False);
        }

        private ProtectedPaths Create(params string[] userPaths)
        {
            var settings = new AppSettings { ProtectedPaths = [.. userPaths] };
            settings.Normalize();

            return new ProtectedPaths(settings, new AppPaths(Path.Combine(this.root, "app")));
        }

        private string CreateFolder(params string[] parts)
        {
            var path = Path.Combine([this.root, .. parts]);
            Directory.CreateDirectory(path);

            return path;
        }
    }
}