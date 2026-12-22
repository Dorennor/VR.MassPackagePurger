using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class AppFilterTests
    {
        private static readonly DateTime Today = new(2026, 12, 15);

        [Test]
        public void HidesSystemComponentsUpdatesAndProtectedByDefault()
        {
            var filters = new FilterSettings();

            Assert.Multiple(() =>
            {
                Assert.That(AppFilter.Matches(CreateApp(isSystemComponent: true), filters, AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(CreateApp(isUpdate: true), filters, AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(CreateApp(source: AppSource.WindowsUpdate), filters, AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(CreateApp(isProtected: true), filters, AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(CreateApp(), filters, AppSearch.Empty, Today), Is.True);
            });
        }

        [Test]
        public void HiddenSourceIsFilteredOut()
        {
            var filters = new FilterSettings { HiddenSources = [AppSource.Store] };

            Assert.Multiple(() =>
            {
                Assert.That(AppFilter.Matches(CreateApp(source: AppSource.Store), filters, AppSearch.Empty, Today), Is.False);
                Assert.That(AppFilter.Matches(CreateApp(source: AppSource.Steam), filters, AppSearch.Empty, Today), Is.True);
            });
        }

        [TestCase(SizeFilter.Over1Gb, 2L * 1024 * 1024 * 1024, ExpectedResult = true)]
        [TestCase(SizeFilter.Over1Gb, 500L * 1024 * 1024, ExpectedResult = false)]
        [TestCase(SizeFilter.Over1Gb, null, ExpectedResult = false)]
        [TestCase(SizeFilter.Unknown, null, ExpectedResult = true)]
        [TestCase(SizeFilter.Any, null, ExpectedResult = true)]
        public bool FiltersBySize(SizeFilter filter, long? size)
        {
            return AppFilter.Matches(CreateApp(size: size), new() { Size = filter }, AppSearch.Empty, Today);
        }

        [TestCase(DateFilter.Last7Days, "2026-12-10", ExpectedResult = true)]
        [TestCase(DateFilter.Last7Days, "2026-12-01", ExpectedResult = false)]
        [TestCase(DateFilter.OlderThanYear, "2025-01-01", ExpectedResult = true)]
        [TestCase(DateFilter.OlderThanYear, "2026-06-01", ExpectedResult = false)]
        [TestCase(DateFilter.Unknown, null, ExpectedResult = true)]
        [TestCase(DateFilter.Last30Days, null, ExpectedResult = false)]
        public bool FiltersByInstallDate(DateFilter filter, string? date)
        {
            DateTime? installDate = null;

            if (date is not null)
                installDate = DateTime.Parse(date, System.Globalization.CultureInfo.InvariantCulture);

            return AppFilter.Matches(CreateApp(installDate: installDate), new() { InstallDate = filter }, AppSearch.Empty, Today);
        }

        [TestCase("discord", ExpectedResult = true)]
        [TestCase("DISCORD INC", ExpectedResult = true)]
        [TestCase(@"AppData\Local\Discord", ExpectedResult = true)]
        [TestCase("steam", ExpectedResult = false)]
        public bool SearchMatchesNamePublisherAndFolder(string search)
        {
            return AppFilter.Matches(CreateApp(), new(), new AppSearch(search, SearchComparison.Contains, SearchTarget.Default, false), Today);
        }

        [TestCase(100L, null, 150L, ExpectedResult = true)]
        [TestCase(100L, 200L, 200L, ExpectedResult = true)]
        [TestCase(100L, 200L, 99L, ExpectedResult = false)]
        [TestCase(null, 200L, 201L, ExpectedResult = false)]
        [TestCase(100L, null, null, ExpectedResult = false)]
        [TestCase(null, null, null, ExpectedResult = true)]
        public bool FiltersByCustomSizeRange(long? min, long? max, long? size)
        {
            var filters = new FilterSettings { Size = SizeFilter.Custom, SizeMinBytes = min, SizeMaxBytes = max };

            return AppFilter.Matches(CreateApp(size: size), filters, AppSearch.Empty, Today);
        }

        [TestCase("2026-01-01", "2026-03-31", "2026-03-31", ExpectedResult = true)]
        [TestCase("2026-01-01", "2026-03-31", "2026-04-01", ExpectedResult = false)]
        [TestCase("2026-01-01", null, "2025-12-31", ExpectedResult = false)]
        [TestCase(null, "2026-03-31", "2020-05-05", ExpectedResult = true)]
        [TestCase("2026-01-01", null, null, ExpectedResult = false)]
        public bool FiltersByCustomDateRange(string? from, string? to, string? date)
        {
            var filters = new FilterSettings
            {
                InstallDate = DateFilter.Custom,
                DateFrom = ParseDate(from),
                DateTo = ParseDate(to),
            };

            // The time of day must not matter for the inclusive last day.
            var installDate = ParseDate(date)?.AddHours(23);

            return AppFilter.Matches(CreateApp(installDate: installDate), filters, AppSearch.Empty, Today);
        }

        private static DateTime? ParseDate(string? text)
        {
            if (text is null)
                return null;

            return DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static InstalledApp CreateApp(
            AppSource source = AppSource.Registry,
            bool isSystemComponent = false,
            bool isUpdate = false,
            bool isProtected = false,
            long? size = null,
            DateTime? installDate = null)
        {
            return new(new AppEntry())
            {
                Name = "Discord",
                Publisher = "Discord Inc.",
                InstallLocation = @"C:\Users\Test\AppData\Local\Discord",
                Source = source,
                IsSystemComponent = isSystemComponent,
                IsUpdate = isUpdate,
                IsProtected = isProtected,
                SizeBytes = size,
                InstallDate = installDate,
            };
        }
    }
}