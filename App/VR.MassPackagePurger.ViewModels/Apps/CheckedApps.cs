using VR.MassPackagePurger.Models.Apps;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// The apps that were checked before a scan. A check returns only to an app that is certainly the same one: a lost check
    /// costs a click, a wrong one an app.
    /// </summary>
    public class CheckedApps
    {
        private readonly HashSet<Identity> identities;

        public CheckedApps(IEnumerable<InstalledApp> checkedApps, IEnumerable<InstalledApp> allApps)
        {
            this.identities = [.. checkedApps.Select(GetIdentity)];
            this.identities.ExceptWith(GetRepeated(allApps));
        }

        /// <summary>
        /// Those of the freshly scanned apps that were checked.
        /// </summary>
        public IReadOnlySet<InstalledApp> FindIn(IReadOnlyCollection<InstalledApp> apps)
        {
            var repeated = GetRepeated(apps).ToHashSet();

            return apps.Where(app => this.identities.Contains(GetIdentity(app)) && !repeated.Contains(GetIdentity(app))).ToHashSet();
        }

        private static IEnumerable<Identity> GetRepeated(IEnumerable<InstalledApp> apps)
        {
            return apps.GroupBy(GetIdentity).Where(group => group.Skip(1).Any()).Select(group => group.Key);
        }

        private static Identity GetIdentity(InstalledApp app)
        {
            return new(app.Key, app.Name, app.Source, app.InstallLocation, app.UninstallString);
        }

        private readonly record struct Identity(string Key, string Name, AppSource Source, string InstallLocation, string UninstallString);
    }
}