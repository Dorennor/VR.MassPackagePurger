using Microsoft.Extensions.Time.Testing;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class InstallDateResolverTests
    {
        private const string Uninstaller = @"C:\Users\Test\AppData\Local\Discord\Update.exe";
        private const string Folder = @"C:\Users\Test\AppData\Local\Discord";

        private FakeFileTimes fileTimes = null!;
        private InstallDateResolver resolver = null!;

        [SetUp]
        public void SetUp()
        {
            this.fileTimes = new();
            var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));
            time.SetLocalTimeZone(TimeZoneInfo.Utc);
            this.resolver = new(this.fileTimes, time, new HelperPrograms(@"C:\Mpp"));
        }

        [Test]
        public void PlausibleReportedDateIsKept()
        {
            var result = this.resolver.Resolve(new(2026, 12, 10), "20261210", Uninstaller, Folder);

            Assert.That(result.Date, Is.EqualTo(new DateTime(2026, 12, 10)));
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.Reported));
        }

        [Test]
        public void DiscordSwappedValueFallsBackToUninstallerTime()
        {
            // Squirrel wrote minutes as the month: "20262912"; BCU read it as 2026-12-29.
            this.fileTimes.Files[Uninstaller] = new(2026, 12, 12, 10, 29, 0);

            var result = this.resolver.Resolve(new(2026, 12, 29), "20262912", Uninstaller, Folder);

            Assert.That(result.Date, Is.EqualTo(new DateTime(2026, 12, 12, 10, 29, 0)));
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.FileTime));
        }

        [Test]
        public void SwappedValueIsRejectedEvenWhenItLooksPastDated()
        {
            // "20260503" with a valid month is trusted; "20261305" (month 13) is not, even though BCU's guess (2026-05-13) is in the past.
            this.fileTimes.Directories[Folder] = new(2026, 1, 2);

            var result = this.resolver.Resolve(new(2026, 5, 13), "20261305", null, Folder);

            Assert.That(result.Date, Is.EqualTo(new DateTime(2026, 1, 2)));
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.FileTime));
        }

        [Test]
        public void FutureDateFallsBackToFolderTime()
        {
            this.fileTimes.Directories[Folder] = new(2025, 3, 4);

            var result = this.resolver.Resolve(new(2027, 1, 1), null, Uninstaller, Folder);

            Assert.That(result.Date, Is.EqualTo(new DateTime(2025, 3, 4)));
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.FileTime));
        }

        [Test]
        public void MissingDateWithoutFilesIsUnknown()
        {
            var result = this.resolver.Resolve(DateTime.MinValue, null, Uninstaller, Folder);

            Assert.That(result.Date, Is.Null);
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.Unknown));
        }

        [Test]
        public void TooOldDateIsRejected()
        {
            var result = this.resolver.Resolve(new(1980, 1, 1), "19800101", null, null);

            Assert.That(result.Date, Is.Null);
        }

        [Test]
        public void ReportedDayGetsTimeFromSameDayKeyWrite()
        {
            this.fileTimes.Files[Uninstaller] = new(2026, 12, 10, 9, 0, 0);
            var keyWritten = new DateTime(2026, 12, 10, 14, 5, 30);

            var result = this.resolver.Resolve(new(2026, 12, 10), "20261210", Uninstaller, Folder, keyWritten);

            Assert.That(result.Date, Is.EqualTo(keyWritten));
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.Reported));
            Assert.That(result.HasTime, Is.True);
        }

        [Test]
        public void KeyWrittenOnAnotherDayIsSkippedForFileTime()
        {
            // An update rewrote the key later; the uninstaller file was created on the install day.
            this.fileTimes.Files[Uninstaller] = new(2026, 12, 10, 9, 15, 0);

            var result = this.resolver.Resolve(new(2026, 12, 10), "20261210", Uninstaller, Folder, new DateTime(2026, 12, 14, 8, 0, 0));

            Assert.That(result.Date, Is.EqualTo(new DateTime(2026, 12, 10, 9, 15, 0)));
            Assert.That(result.HasTime, Is.True);
        }

        [Test]
        public void NoSameDayTimeKeepsDayOnly()
        {
            var result = this.resolver.Resolve(new(2026, 12, 10), "20261210", Uninstaller, Folder, new DateTime(2026, 12, 14, 8, 0, 0));

            Assert.That(result.Date, Is.EqualTo(new DateTime(2026, 12, 10)));
            Assert.That(result.HasTime, Is.False);
        }

        [Test]
        public void SteamGameUsesFolderCreationNotLastWriteOrSteamExe()
        {
            const string game = @"D:\Games\SteamLibrary\steamapps\common\ELDEN RING";
            const string steam = @"C:\Program Files (x86)\Steam\steam.exe";
            var lastPatch = new DateTime(2026, 12, 16, 21, 3, 0);
            this.fileTimes.LastWrites[game] = lastPatch;
            this.fileTimes.Directories[game] = new(2025, 6, 1, 18, 40, 0);
            this.fileTimes.Files[steam] = new(2019, 2, 2);

            // No InstallDate value: BCU reported the folder's last write time.
            var result = this.resolver.Resolve(lastPatch, null, steam, game);

            Assert.That(result.Date, Is.EqualTo(new DateTime(2025, 6, 1, 18, 40, 0)));
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.FileTime));
        }

        [Test]
        public void DateOfOurOwnHelperIsNotUsed()
        {
            const string helper = @"C:\MPP\ScriptHelper.exe";
            this.fileTimes.Files[helper] = new(2026, 12, 14, 20, 22, 0);

            var result = this.resolver.Resolve(DateTime.MinValue, null, helper, null);

            Assert.That(result.Date, Is.Null);
            Assert.That(result.Source, Is.EqualTo(InstallDateSource.Unknown));
        }

        [TestCase("20261210", ExpectedResult = false)]
        [TestCase("20262912", ExpectedResult = true)]
        [TestCase("20260012", ExpectedResult = true)]
        [TestCase("2026-12-10", ExpectedResult = false)]
        [TestCase("", ExpectedResult = false)]
        [TestCase(null, ExpectedResult = false)]
        public bool DetectsGuessedRegistryValues(string? raw)
        {
            return InstallDateResolver.IsGuessedRegistryValue(raw);
        }
    }
}