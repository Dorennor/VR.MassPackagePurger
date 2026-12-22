using VR.MassPackagePurger.Apps.Details;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Details
{
    public class ProgramFolderTests
    {
        private DirectoryInfo root = null!;

        [SetUp]
        public void CreateFolder()
        {
            this.root = Directory.CreateTempSubdirectory("MppPrograms_");
        }

        [TearDown]
        public void DeleteFolder()
        {
            this.root.Delete(true);
        }

        [Test]
        public void ProgramsOfTheFolderAndItsBinaryFolders()
        {
            this.Add("Studio.exe");
            this.Add("7z.exe");
            this.Add(@"bin\Tool.exe");
            this.Add(@"x64\Native.exe");
            this.Add(@"plugins\Plugin.exe");
            this.Add(@"en-US\Text.exe");
            this.Add(@"abc\Short.exe");

            var folder = ProgramFolder.Scan(this.root);

            Assert.Multiple(() =>
            {
                Assert.That(folder.Programs.Select(file => file.Name), Is.EquivalentTo((string[])["Studio.exe", "Tool.exe", "Native.exe"]));
                Assert.That(folder.BinaryFolders.Select(child => child.Name), Is.EquivalentTo((string[])["bin", "x64"]));
                Assert.That(folder.OtherFolders.Select(child => child.Name), Is.EqualTo((string[])["plugins"]));
            });
        }

        [Test]
        public void ShortNamesCountWhenThereIsNothingElse()
        {
            this.Add(@"abc\Short.exe");

            Assert.That(ProgramFolder.Scan(this.root).OtherFolders.Select(child => child.Name), Is.EqualTo((string[])["abc"]));
        }

        [Test]
        public void MainProgramFirstUninstallerLast()
        {
            FileInfo[] files = [new("unins000.exe"), new("CrashReporter.exe"), new("Studio.exe")];

            Assert.That(ProgramRanking.Sort(files, "Studio").Select(file => file.Name), Is.EqualTo((string[])["Studio.exe", "CrashReporter.exe", "unins000.exe"]));
        }

        private void Add(string path)
        {
            var file = new FileInfo(Path.Combine(this.root.FullName, path));
            file.Directory!.Create();
            File.WriteAllText(file.FullName, "MZ");
        }
    }
}
