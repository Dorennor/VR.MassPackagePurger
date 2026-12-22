using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Models.Updates;
using VR.MassPackagePurger.Services.Updates;
using VR.MassPackagePurger.Tests.Leftovers;

namespace VR.MassPackagePurger.Tests.Updates
{
    public class UpdateServiceTests
    {
        private const string Downloads = "https://github.com/Dorennor/VR.MassPackagePurger/releases/download/";
        private static readonly byte[] Setup = [.. Enumerable.Range(0, 300_000).Select(number => (byte)number)];

        private AppPaths paths = null!;

        [SetUp]
        public void CreateFolder()
        {
            this.paths = new(Path.Combine(TestContext.CurrentContext.WorkDirectory, "Update_" + Guid.NewGuid().ToString("N")));
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(this.paths.BaseDirectory))
                Directory.Delete(this.paths.BaseDirectory, true);
        }

        [TestCase("0.3.9", true)]
        [TestCase("0.4.0", false)]
        [TestCase("0.10.0", false)]
        public async Task OnlyANewerVersionIsFound(string current, bool expected)
        {
            using var service = this.Create(Release());

            var update = await service.FindAsync(Version.Parse(current), CancellationToken.None);

            Assert.That(update is not null, Is.EqualTo(expected));
        }

        [Test]
        public void ReleaseIsRead()
        {
            var update = ReleaseReader.Read(Release(), Downloads);

            Assert.Multiple(() =>
            {
                Assert.That(update.Version, Is.EqualTo(new Version(0, 4, 0)));
                Assert.That(update.Setup.AbsoluteUri, Is.EqualTo(Downloads + "v0.4.0/MassPackagePurgerSetup-0.4.0.exe"));
                Assert.That(update.Sha256, Is.EqualTo("ab12"));
                Assert.That(update.Notes, Is.EqualTo("New: file, see 0.3.0."));
            });
        }

        [TestCase("tag", "sha256:ab12", Downloads, "0.4.0")]
        [TestCase("v0.4.0", "", Downloads, "0.4.0")]
        [TestCase("v0.4.0", "sha256:ab12", "https://example.com/", "0.4.0")]
        [TestCase("v0.4.0", "sha256:ab12", Downloads, "0.3.0")]
        public void ReleaseWithoutAUsableInstallerIsRefused(string tag, string digest, string address, string fileVersion)
        {
            Assert.That(() => ReleaseReader.Read(Release(tag, digest, address, fileVersion), Downloads), Throws.InstanceOf<IOException>());
        }

        [TestCase("<html>")]
        [TestCase("[]")]
        [TestCase("{}")]
        public void OtherAnswersAreRefused(string answer)
        {
            Assert.That(() => ReleaseReader.Read(Encoding.UTF8.GetBytes(answer), Downloads), Throws.InstanceOf<IOException>());
        }

        [Test]
        public async Task DownloadedInstallerIsKept()
        {
            using var service = this.Create(Setup);

            var path = await service.DownloadAsync(Update(Setup), null, CancellationToken.None);

            Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(Setup));
        }

        [Test]
        public void DamagedInstallerIsDeleted()
        {
            using var service = this.Create(Setup);

            Assert.Multiple(() =>
            {
                Assert.That(async () => await service.DownloadAsync(Update([1]), null, CancellationToken.None), Throws.InstanceOf<IOException>());
                Assert.That(Directory.Exists(this.paths.UpdatesDirectory), Is.False);
            });
        }

        [Test]
        public void FileChangedAfterTheDownloadIsNotStarted()
        {
            Directory.CreateDirectory(this.paths.UpdatesDirectory);
            var path = Path.Combine(this.paths.UpdatesDirectory, "setup.exe");
            File.WriteAllBytes(path, [2]);
            using var service = this.Create(null);

            Assert.That(service.TryInstall(Update(Setup), path), Is.False);
        }

        [Test]
        public void InstallerUpdatesThisFolderAndStartsTheAppAgain()
        {
            var start = UpdateService.CreateStart(@"C:\setup.exe", @"D:\My Programs\Purger\");

            Assert.That(start.ArgumentList, Is.EqualTo((string[])["/SILENT", "/NORESTART", "/UPDATE=1", @"/DIR=D:\My Programs\Purger"]));
        }

        private static AppUpdate Update(byte[] expected)
        {
            return new(new(0, 4, 0), string.Empty, new("https://github.com/page"), new(Downloads + "setup.exe"), Convert.ToHexString(SHA256.HashData(expected)));
        }

        private static byte[] Release(string tag = "v0.4.0", string digest = "sha256:ab12", string address = Downloads, string fileVersion = "0.4.0")
        {
            var file = $"MassPackagePurgerSetup-{fileVersion}.exe";

            return Encoding.UTF8.GetBytes($$"""
                {
                  "tag_name": "{{tag}}", "html_url": "https://github.com/page", "body": "**New:** `file`, see [0.3.0](https://github.com/old).",
                  "assets": [
                    { "name": "notes.txt", "digest": "sha256:00", "browser_download_url": "{{address}}notes.txt" },
                    { "name": "{{file}}", "digest": "{{digest}}", "browser_download_url": "{{address}}v0.4.0/{{file}}" }
                  ]
                }
                """);
        }

        private UpdateService Create(byte[]? answer)
        {
            return new(this.paths, NullLogger<UpdateService>.Instance, new AnswerHandler(answer));
        }
    }
}
