using VR.MassPackagePurger.Models.History;
using VR.MassPackagePurger.Models.Storage;
using VR.MassPackagePurger.Services.History;

namespace VR.MassPackagePurger.Tests.History
{
    public class JsonHistoryStoreTests
    {
        private string folder = string.Empty;
        private JsonHistoryStore store = null!;

        [SetUp]
        public void SetUp()
        {
            this.folder = Directory.CreateTempSubdirectory("MppHistory_").FullName;
            this.store = new(new AppPaths(this.folder));
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(this.folder, true);
        }

        [Test]
        public void NewestEntryComesFirst()
        {
            this.store.Add(Entry("Старий", 1));
            this.store.Add(Entry("New", 2));

            var entries = this.store.Load();

            Assert.Multiple(() =>
            {
                Assert.That(entries.Select(entry => entry.Apps[0].Name), Is.EqualTo((string[])["New", "Старий"]));
                Assert.That(entries[1].Apps[0], Is.EqualTo(new HistoryApp("Старий", "1.0", true)));
                Assert.That(entries[1].LeftoversBytes, Is.EqualTo(5));
            });
        }

        [Test]
        public void ClearedHistoryIsEmpty()
        {
            this.store.Add(Entry("App", 1));

            this.store.Clear();

            Assert.That(this.store.Load(), Is.Empty);
        }

        [Test]
        public void DamagedFileIsKeptAside()
        {
            var path = new AppPaths(this.folder).HistoryFilePath;
            File.WriteAllText(path, "[{ broken");

            this.store.Add(Entry("App", 1));

            Assert.Multiple(() =>
            {
                Assert.That(this.store.Load(), Has.Count.EqualTo(1));
                Assert.That(File.ReadAllText(path + ".old"), Is.EqualTo("[{ broken"));
            });
        }

        private static HistoryEntry Entry(string name, int day)
        {
            return new() { Date = new(2026, 1, day, 0, 0, 0, TimeSpan.Zero), Apps = [new(name, "1.0", true)], LeftoversBytes = 5 };
        }
    }
}