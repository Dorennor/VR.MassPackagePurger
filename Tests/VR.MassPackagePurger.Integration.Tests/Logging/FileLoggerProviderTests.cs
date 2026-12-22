using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Integration.Tests.Logging
{
    public class FileLoggerProviderTests
    {
        private string folder = string.Empty;

        private string LogPath => Path.Combine(this.folder, "Logs", FileLoggerProvider.FileName);

        [SetUp]
        public void SetUp()
        {
            this.folder = Path.Combine(Path.GetTempPath(), "MppTests-" + Guid.NewGuid());
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(this.folder))
                Directory.Delete(this.folder, true);
        }

        [Test]
        public void NothingLogged_LeavesNoFile()
        {
            using (var provider = this.Create())
                provider.CreateLogger("Some.Place");

            Assert.That(this.folder, Does.Not.Exist);
        }

        [Test]
        public void Error_IsWrittenWithItsPlaceAndDetails()
        {
            using (var provider = this.Create())
                provider.CreateLogger("Some.Place").LogError(new IOException("broken"), "Reading {Name} failed", "Файл");

            var text = File.ReadAllText(this.LogPath);

            Assert.That(text, Does.Contain("Place: Reading Файл failed").And.Contain("System.IO.IOException: broken"));
        }

        [Test]
        public void SeveralWritersAtOnce_LoseNothing()
        {
            using (var first = this.Create())
            using (var second = this.Create())
            {
                ILogger[] loggers = [first.CreateLogger("First"), second.CreateLogger("Second")];
                Parallel.For(0, 2000, number => loggers[number % 2].LogInformation("line {Number} end", number));
            }

            var lines = File.ReadAllLines(this.LogPath);

            Assert.Multiple(() =>
            {
                Assert.That(lines, Has.Length.EqualTo(2000));
                Assert.That(lines, Has.All.EndsWith(" end"));
            });
        }

        [Test]
        public void LargeFile_IsKeptAsTheOldOne()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(this.LogPath)!);
            File.WriteAllText(this.LogPath, new string('x', 100));

            using (var provider = new FileLoggerProvider(this.LogPath, TimeProvider.System, 50))
                provider.CreateLogger("Place").LogInformation("new");

            Assert.Multiple(() =>
            {
                Assert.That(File.ReadAllText(Path.ChangeExtension(this.LogPath, ".old.log")), Has.Length.EqualTo(100));
                Assert.That(File.ReadAllLines(this.LogPath), Has.Length.EqualTo(1));
            });
        }

        [Test]
        public void FileThatCannotBeWritten_IsNoProblem()
        {
            Directory.CreateDirectory(this.LogPath);
            using var provider = this.Create();

            Assert.That(() => provider.CreateLogger("Place").LogInformation("lost"), Throws.Nothing);
        }

        private FileLoggerProvider Create()
        {
            return new(this.LogPath, TimeProvider.System);
        }
    }
}
