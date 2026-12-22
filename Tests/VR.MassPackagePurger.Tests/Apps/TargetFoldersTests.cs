using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class TargetFoldersTests
    {
        private string root = string.Empty;

        [SetUp]
        public void CreateFolders()
        {
            this.root = Path.Combine(Path.GetTempPath(), "VrTargetFolders_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(this.root, "App", "bin"));
            File.WriteAllText(Path.Combine(this.root, "App", "bin", "app.exe"), string.Empty);
            Directory.CreateDirectory(Path.Combine(this.root, "Other"));
        }

        [TearDown]
        public void DeleteFolders()
        {
            Directory.Delete(this.root, true);
        }

        [Test]
        public void FileGivesItsFolderAndNestedFoldersCollapse()
        {
            var app = Path.Combine(this.root, "App");
            var exe = Path.Combine(app, "bin", "app.exe");

            var folders = TargetFolders.Resolve([exe, app, $"\"{exe}\" --flag", Path.Combine(this.root, "Other")]);

            Assert.That(folders, Is.EqualTo((string[])[app, Path.Combine(this.root, "Other")]));
        }

        [Test]
        public void SkipsMissingAndSystemFolders()
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

            var folders = TargetFolders.Resolve([Path.Combine(this.root, "Missing", "x.exe"), windows]);

            Assert.That(folders, Is.Empty);
        }

        [TestCase(@"C:\Apps\Tool", @"C:\Apps\Tool", true)]
        [TestCase(@"C:\Apps\Tool\", @"C:\apps\tool\bin", true)]
        [TestCase(@"C:\Apps\Tool", @"C:\Apps\Toolbox", false)]
        [TestCase(@"C:\Apps\Tool", "", false)]
        public void IsInside(string folder, string path, bool expected)
        {
            Assert.That(TargetFolders.IsInside(folder, path), Is.EqualTo(expected));
        }
    }
}