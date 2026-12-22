using VR.MassPackagePurger.Apps.Matching;
using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.Services.Apps
{
    /// <summary>
    /// BCU's "you might also want to uninstall": other apps related to the targets (same product family, updates,
    /// add-ons), skipping system components and protected apps.
    /// </summary>
    public static class RelatedApps
    {
        /// <summary>
        /// BCU's wizard uses -3: a loose match, the user decides.
        /// </summary>
        private const int MinimumScore = -3;

        public static IReadOnlyList<InstalledApp> Find(IReadOnlyList<InstalledApp> targets, IReadOnlyList<InstalledApp> allApps)
        {
            var targetSet = targets.ToHashSet();

            return [.. allApps
                .Where(app => !targetSet.Contains(app) && !app.IsSystemComponent && !app.IsProtected)
                .Where(app => targets.Any(target => AppMatcher.GetScore(app.Entry, target.Entry) > MinimumScore))
                .OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase)];
        }
    }
}