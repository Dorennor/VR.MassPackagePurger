using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Leftovers.Finders;
using VR.MassPackagePurger.Leftovers.Finders.Registry;
using VR.MassPackagePurger.Leftovers.Finders.Registry.Com;

namespace VR.MassPackagePurger.Leftovers
{
    public static class LeftoverServices
    {
        /// <summary>
        /// Needs AddStartup and an IProcessRunner. An item found twice keeps the category of the first finder.
        /// </summary>
        public static IServiceCollection AddLeftovers(this IServiceCollection services)
        {
            ILeftoverFinder[] finders =
            [
                new CompatibilityFinder(CompatibilityFinder.DefaultKeys),
                new AudioPolicyFinder(AudioPolicyFinder.DefaultKey),
                new ComFinder(ComFinder.DefaultRoots),
                new EventLogFinder(EventLogFinder.DefaultKey),
                new FirewallFinder(FirewallFinder.DefaultKeys),
                new HeapLeakFinder(HeapLeakFinder.DefaultKey),
                new InstallerFolderFinder(InstallerFolderFinder.DefaultKeys),
                new RegisteredAppFinder(RegisteredAppFinder.DefaultRoots),
                new SoftwareKeyFinder(SoftwareKeyFinder.DefaultRoots),
                new TracingFinder(TracingFinder.DefaultKey),
                new UninstallerKeyFinder(UninstallerKeyFinder.DefaultProductKeys),
                new UserAssistFinder(UserAssistFinder.DefaultKeys),
                new ShortcutFinder(ShortcutFinder.DefaultPlaces),
                new StartupFinder(),
                new FolderFinder(),
                new InstallLocationFinder(),
                new PrefetchFinder(PrefetchFinder.DefaultFolder),
                new UninstallerFolderFinder(),
                new ErrorReportFinder(ErrorReportFinder.DefaultFolders),
                new SteamCacheFinder(),
                new CleanupCommandFinder(),
            ];

            foreach (var finder in finders)
                services.AddSingleton(finder);

            services.AddSingleton<ILeftoverSearch, LeftoverSearch>();

            return services.AddSingleton<ILeftoverActions, LeftoverActions>();
        }
    }
}
