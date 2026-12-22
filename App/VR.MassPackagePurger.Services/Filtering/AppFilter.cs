using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.Services.Filtering
{
    /// <summary>
    /// The app list filter: quick filter, visibility toggles, hidden sources, size and install date ranges, then the
    /// search.
    /// </summary>
    public static class AppFilter
    {
        private const long Mb = 1024L * 1024;

        public static bool Matches(InstalledApp app, FilterSettings filters, AppSearch search, DateTime today)
        {
            if (!MatchesShowOnly(app, filters.ShowOnly))
                return false;

            if (!MatchesToggles(app, filters))
                return false;

            if (filters.HiddenSources.Contains(app.Source))
                return false;

            if (!MatchesSize(app.SizeBytes, filters))
                return false;

            if (!MatchesDate(app.InstallDate, filters, today))
                return false;

            return search.Matches(app);
        }

        public static bool IsUpdate(InstalledApp app)
        {
            return app.IsUpdate || app.Source == AppSource.WindowsUpdate;
        }

        public static bool IsMicrosoft(InstalledApp app)
        {
            return app.Publisher.Contains("Microsoft", StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesShowOnly(InstalledApp app, ShowOnlyFilter showOnly)
        {
            switch (showOnly)
            {
                case ShowOnlyFilter.SystemComponents:
                    return app.IsSystemComponent;

                case ShowOnlyFilter.Autostart:
                    return app.StartupEntryCount > 0;

                case ShowOnlyFilter.WebBrowsers:
                    return app.IsWebBrowser;

                case ShowOnlyFilter.Tweaks:
                    return app.IsTweak;

                case ShowOnlyFilter.Updates:
                    return IsUpdate(app);

                case ShowOnlyFilter.Invalid:
                    return !app.IsValid && app.Source != AppSource.Orphan;

                default:
                    return true;
            }
        }

        /// <summary>
        /// The "also show" toggles. A quick filter for one kind shows that kind even when its toggle hides it.
        /// </summary>
        private static bool MatchesToggles(InstalledApp app, FilterSettings filters)
        {
            var only = filters.ShowOnly;

            if (!filters.ShowSystemComponents && only != ShowOnlyFilter.SystemComponents && app.IsSystemComponent)
                return false;

            if (!filters.ShowUpdates && only != ShowOnlyFilter.Updates && IsUpdate(app))
                return false;

            if (!filters.ShowTweaks && only != ShowOnlyFilter.Tweaks && app.IsTweak)
                return false;

            if (!filters.ShowInvalid && only != ShowOnlyFilter.Invalid && !app.IsValid)
                return false;

            if (!filters.ShowProtected && app.IsProtected)
                return false;

            return !filters.HideMicrosoft || !IsMicrosoft(app);
        }

        private static bool MatchesSize(long? size, FilterSettings filters)
        {
            switch (filters.Size)
            {
                case SizeFilter.Custom:
                    return InRange(size, filters.SizeMinBytes, filters.SizeMaxBytes);

                case SizeFilter.Over100Mb:
                    return size >= 100 * Mb;

                case SizeFilter.Over1Gb:
                    return size >= 1024 * Mb;

                case SizeFilter.Over10Gb:
                    return size >= 10 * 1024 * Mb;

                case SizeFilter.Unknown:
                    return size is null;

                default:
                    return true;
            }
        }

        private static bool MatchesDate(DateTime? date, FilterSettings filters, DateTime today)
        {
            switch (filters.InstallDate)
            {
                case DateFilter.Custom:
                    return InRange(date?.Date, filters.DateFrom?.Date, filters.DateTo?.Date);

                case DateFilter.Last7Days:
                    return date >= today.AddDays(-7);

                case DateFilter.Last30Days:
                    return date >= today.AddDays(-30);

                case DateFilter.LastYear:
                    return date >= today.AddYears(-1);

                case DateFilter.OlderThanYear:
                    return date < today.AddYears(-1);

                case DateFilter.Unknown:
                    return date is null;

                default:
                    return true;
            }
        }

        /// <summary>
        /// Inclusive range; an unknown value only passes when there are no bounds at all.
        /// </summary>
        private static bool InRange<T>(T? value, T? min, T? max)
            where T : struct, IComparable<T>
        {
            if (min is null && max is null)
                return true;

            if (value is not { } known)
                return false;

            if (min is { } low && known.CompareTo(low) < 0)
                return false;

            return max is not { } high || known.CompareTo(high) <= 0;
        }
    }
}