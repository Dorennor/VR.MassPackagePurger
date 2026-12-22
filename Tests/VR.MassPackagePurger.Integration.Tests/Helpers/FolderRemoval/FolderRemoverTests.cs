using System.Diagnostics;

using VR.MassPackagePurger.Helpers.FolderRemoval;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.FolderRemoval
{
    public class FolderRemoverTests
    {
        private readonly FolderRemover remover = new();
        private string root = string.Empty;
        private string app = string.Empty;
        private string outside = string.Empty;

        [SetUp]
        public void SetUp()
        {
            this.root = Directory.CreateTempSubdirectory("mpp-folder-").FullName;
            this.app = Directory.CreateDirectory(Path.Combine(this.root, "App")).FullName;
            this.outside = Directory.CreateDirectory(Path.Combine(this.root, "Outside")).FullName;
            Directory.CreateDirectory(Path.Combine(this.app, "Data"));
            File.WriteAllText(Path.Combine(this.app, "app.exe"), "12345");
            File.WriteAllText(Path.Combine(this.app, "Data", "a.txt"), "123");
            File.WriteAllText(Path.Combine(this.outside, "keep.txt"), "mine");
        }

        [TearDown]
        public void TearDown()
        {
            var link = Path.Combine(this.app, "Link");

            // .NET's own recursive delete stumbles over a junction.
            if (Directory.Exists(link))
                Directory.Delete(link);

            Directory.Delete(this.root, true);
        }

        [Test]
        public void Delete_WholeFolder_WithReadOnlyFiles()
        {
            File.SetAttributes(Path.Combine(this.app, "Data", "a.txt"), FileAttributes.ReadOnly);

            Assert.That(this.remover.Delete([this.app]), Is.Empty);
            Assert.That(Directory.Exists(this.app), Is.False);
        }

        [Test]
        public void Delete_JunctionInside_LeavesItsTargetAlone()
        {
            this.CreateJunction();

            Assert.That(this.remover.Delete([this.app]), Is.Empty);
            Assert.That(Directory.Exists(this.app), Is.False);
            Assert.That(File.Exists(Path.Combine(this.outside, "keep.txt")), Is.True);
        }

        [Test]
        public void Delete_LockedFile_IsReportedAndTheRestGoes()
        {
            var locked = Path.Combine(this.app, "Data", "a.txt");

            using (File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                var failures = this.remover.Delete([this.app]);

                Assert.That(failures.Select(failure => failure.Path), Is.EqualTo((string[])[locked]));
                Assert.That(File.Exists(Path.Combine(this.app, "app.exe")), Is.False);
            }

            Assert.That(File.Exists(locked), Is.True);
        }

        [Test]
        public void Delete_MissingPath_IsNothing()
        {
            Assert.That(this.remover.Delete([Path.Combine(this.root, "None")]), Is.Empty);
        }

        [Test]
        public void Read_SumsSizes_FoldersFirst_LinkIsEmpty()
        {
            this.CreateJunction();
            var entry = this.remover.Read(this.app);
            var link = entry.Children.Single(child => child.Name == "Link");

            Assert.That(entry.Size, Is.EqualTo(8));
            Assert.That(entry.Children.Select(child => child.Name), Is.EqualTo((string[])["Data", "Link", "app.exe"]));
            Assert.That(link.IsLink, Is.True);
            Assert.That(link.Children, Is.Empty);
        }

        [TestCase(@"C:\")]
        [TestCase(@"C:\Windows")]
        [TestCase(@"C:\Windows\System32\drivers")]
        [TestCase(@"C:\Program Files\")]
        [TestCase(@"C:\Users")]
        public void IsShared_SystemFolders(string path)
        {
            Assert.That(FolderGuard.IsShared(path), Is.True);
        }

        [TestCase(@"C:\Program Files\Some App")]
        [TestCase(@"D:\Games\Some Game")]
        public void IsShared_AppFolder_IsNot(string path)
        {
            Assert.That(FolderGuard.IsShared(path), Is.False);
        }

        [TestCase(@"C:\App", false, @"C:\App\")]
        [TestCase(@"C:\My App", true, "/Q", "C:\\My App\\\"")]
        [TestCase("", false)]
        [TestCase("", true, "/q")]
        [TestCase("", false, "App")]
        [TestCase("", false, @"C:\App", @"D:\App")]
        public void Parse(string folder, bool isQuiet, params string[] args)
        {
            var parsed = RemovalCommandLine.Parse(args);

            Assert.That(parsed.Folder, Is.EqualTo(folder));
            Assert.That(parsed.IsQuiet, Is.EqualTo(isQuiet));
        }

        private void CreateJunction()
        {
            var link = Path.Combine(this.app, "Link");
            using var process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{this.outside}\"") { CreateNoWindow = true });
            process?.WaitForExit();

            Assert.That(Directory.Exists(link), Is.True);
        }
    }
}
