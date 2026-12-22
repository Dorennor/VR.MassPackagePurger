using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Apps.Sources.Folders;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class AppFoldersTests
    {
        private DirectoryInfo root = null!;

        [SetUp]
        public void CreateFolder()
        {
            this.root = Directory.CreateTempSubdirectory("MppFolders_");
        }

        [TearDown]
        public void DeleteFolder()
        {
            this.root.Delete(true);
        }

        [Test]
        public void AppAndPublisherComeFromTheFolders()
        {
            this.Add(@"Studio\Studio.exe");
            this.Add(@"Contoso\Photos\bin\Photos.exe");

            var apps = this.Search([]);

            Assert.Multiple(() =>
            {
                Assert.That(apps.Select(app => app.DisplayName), Is.EquivalentTo((string[])["Studio", "Photos"]));
                Assert.That(apps.Single(app => app.DisplayName == "Photos").InstallLocation, Is.EqualTo(this.GetPath(@"Contoso\Photos")));
                Assert.That(apps.Single(app => app.DisplayName == "Photos").Publisher, Is.EqualTo("Contoso"));
                Assert.That(apps.All(app => app.IsOrphaned && !app.IsRegistered), Is.True);
            });
        }

        /// <summary>
        /// The neighbour's name starts with the name of the known app's folder, so it was taken for a part of it.
        /// </summary>
        [Test]
        public void KnownAppHidesItsFolderButNotItsNeighbour()
        {
            this.Add(@"Studio\Studio.exe");
            this.Add(@"Studio Two\StudioTwo.exe");

            var apps = this.Search([new AppEntry { InstallLocation = this.GetPath("Studio") + "\\" }]);

            Assert.That(apps.Select(app => app.DisplayName), Is.EqualTo((string[])["Studio Two"]));
        }

        [Test]
        public void FolderOfARegisteredIconIsTaken()
        {
            this.Add(@"Studio\Studio.exe");

            Assert.That(this.Search([new AppEntry { DisplayIcon = $"\"{this.GetPath(@"Studio\Studio.exe")}\",0" }]), Is.Empty);
        }

        [Test]
        public void AppThatClaimsAllProgramsHidesNone()
        {
            this.Add(@"Studio\Studio.exe");

            Assert.That(this.Search([new AppEntry { InstallLocation = this.root.FullName }]), Has.Count.EqualTo(1));
        }

        [Test]
        public void FilesOfAnInstalledProductAreNoAppOfTheirOwn()
        {
            this.Add(@"Runtime\tool.exe");
            this.Add(@"Mixed\tool.exe");
            this.Add(@"Mixed\own.exe");

            var apps = this.Search([], this.GetPath(@"Runtime\tool.exe"), this.GetPath(@"Mixed\tool.exe"));

            Assert.That(apps.Select(app => app.DisplayName), Is.EqualTo((string[])["Mixed"]));
        }

        [Test]
        public void OneFolderOnRequest()
        {
            this.Add(@"Studio\Studio.exe");

            var apps = this.Create([]).SearchFolder(this.GetPath("Studio"), []);

            Assert.That(apps.Single().DisplayName, Is.EqualTo("Studio"));
        }

        private string GetPath(string relative)
        {
            return Path.Combine(this.root.FullName, relative);
        }

        private void Add(string relative)
        {
            var file = new FileInfo(this.GetPath(relative));
            file.Directory!.Create();
            File.WriteAllText(file.FullName, "MZ");
        }

        private List<AppEntry> Search(IReadOnlyCollection<AppEntry> known, params string[] installedPrograms)
        {
            // The PC's own Program Files are searched as well: only what is in the test's folder counts
            return
            [
                .. this.Create(installedPrograms)
                    .Search(known, CancellationToken.None)
                    .SelectMany(apps => apps)
                    .Where(app => app.InstallLocation!.StartsWith(this.root.FullName, StringComparison.OrdinalIgnoreCase)),
            ];
        }

        private AppFolders Create(string[] installedPrograms)
        {
            return new(new AppScanOptions(), new ProgramFolders([this.root.FullName]), installedPrograms.ToHashSet(StringComparer.OrdinalIgnoreCase));
        }
    }
}
