using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.Leftovers;

namespace VR.MassPackagePurger.Tests.Leftovers
{
    public class SaveListUpdaterTests
    {
        private static readonly byte[] List = new byte[200_000];

        private readonly FakeTimeProvider time = new(DateTimeOffset.UtcNow);
        private AppPaths paths = null!;

        [SetUp]
        public void CreateFolder()
        {
            this.paths = new(Path.Combine(TestContext.CurrentContext.WorkDirectory, "SaveList_" + Guid.NewGuid().ToString("N")));
        }

        [TearDown]
        public void DeleteFolder()
        {
            if (Directory.Exists(this.paths.BaseDirectory))
                Directory.Delete(this.paths.BaseDirectory, true);
        }

        [Test]
        public async Task MissingListIsDownloadedOnce()
        {
            var handler = await this.UpdateAsync(List, 2);

            Assert.Multiple(() =>
            {
                Assert.That(new FileInfo(this.paths.SaveListPath).Length, Is.EqualTo(List.Length));
                Assert.That(Directory.GetFiles(Path.GetDirectoryName(this.paths.SaveListPath)!), Has.Length.EqualTo(1));
                Assert.That(handler.RequestCount, Is.EqualTo(1));
            });
        }

        [TestCase(6, 0)]
        [TestCase(8, 1)]
        public async Task ListIsRenewedAfterAWeek(int days, int expectedRequests)
        {
            this.AddOldList(days);

            var handler = await this.UpdateAsync(List);

            Assert.That(handler.RequestCount, Is.EqualTo(expectedRequests));
        }

        [Test]
        public async Task WithoutAConnectionTheOldListStaysAndOneTryIsEnough()
        {
            this.AddOldList(30);

            var handler = await this.UpdateAsync(null, 3);

            Assert.Multiple(() =>
            {
                Assert.That(File.ReadAllText(this.paths.SaveListPath), Is.EqualTo("old"));
                Assert.That(handler.RequestCount, Is.EqualTo(1));
            });
        }

        [Test]
        public async Task ErrorPageIsNoList()
        {
            this.AddOldList(30);

            await this.UpdateAsync("<html>"u8.ToArray());

            Assert.That(File.ReadAllText(this.paths.SaveListPath), Is.EqualTo("old"));
        }

        private void AddOldList(int days)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(this.paths.SaveListPath)!);
            File.WriteAllText(this.paths.SaveListPath, "old");
            File.SetLastWriteTimeUtc(this.paths.SaveListPath, this.time.GetUtcNow().UtcDateTime.AddDays(-days));
        }

        private async Task<AnswerHandler> UpdateAsync(byte[]? answer, int times = 1)
        {
            using var handler = new AnswerHandler(answer);
            using var updater = new SaveListUpdater(this.paths, this.time, NullLogger<SaveListUpdater>.Instance, handler);

            for (var i = 0; i < times; i++)
                await updater.UpdateAsync(CancellationToken.None);

            return handler;
        }
    }
}
