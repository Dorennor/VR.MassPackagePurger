using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;

namespace VR.MassPackagePurger.Services.Uninstall
{
    /// <summary>
    /// BCU's "intelligent uninstaller sorting" (AppUninstaller.SortIntelligently).
    /// </summary>
    public static class UninstallOrder
    {
        public static IReadOnlyList<UninstallRequest> Sort(IEnumerable<UninstallRequest> requests)
        {
            return [.. requests
                // Simple deletes last, so real uninstallers get to run first.
                .OrderBy(request => request.App.Entry.UninstallerKind == UninstallerType.SimpleDelete)
                // Loud first: the user answers their windows while the quiet ones wait.
                .ThenBy(request => IsQuiet(request))
                // Updates, system components and protected apps are usually removed by their parent.
                .ThenBy(request => request.App.IsUpdate)
                .ThenBy(request => request.App.IsSystemComponent)
                .ThenBy(request => request.App.IsProtected)
                // Size buckets (digits of the KB size / 4): big apps first.
                .ThenByDescending(request => SizeBucket(request.App))
                // MSI tends to take the longest.
                .ThenByDescending(request => request.App.Entry.UninstallerKind == UninstallerType.Msiexec)
                .ThenByDescending(request => SizeKb(request.App))];
        }

        private static bool IsQuiet(UninstallRequest request)
        {
            return request.Quiet && request.App.CanUninstallQuietly;
        }

        private static long SizeKb(InstalledApp app)
        {
            return Math.Max(0, app.SizeBytes ?? 0) / 1024;
        }

        private static double SizeBucket(InstalledApp app)
        {
            var kb = SizeKb(app);

            if (kb <= 0)
                return 0;

            return Math.Round(Math.Floor(Math.Log10(kb) + 1) / 4);
        }
    }
}