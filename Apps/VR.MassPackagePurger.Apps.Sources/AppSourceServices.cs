/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Apps.Sources.Chocolatey;
using VR.MassPackagePurger.Apps.Sources.Oculus;
using VR.MassPackagePurger.Apps.Sources.Scoop;
using VR.MassPackagePurger.Apps.Sources.Steam;
using VR.MassPackagePurger.Apps.Sources.StoreApps;
using VR.MassPackagePurger.Apps.Sources.Tweaks;
using VR.MassPackagePurger.Apps.Sources.WindowsFeatures;
using VR.MassPackagePurger.Apps.Sources.WindowsUpdates;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Helpers.Oculus;
using VR.MassPackagePurger.Helpers.Script;
using VR.MassPackagePurger.Helpers.Steam;
using VR.MassPackagePurger.Helpers.StoreApps;
using VR.MassPackagePurger.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Apps.Sources
{
    public static class AppSourceServices
    {
        /// <summary>
        /// The order counts: when two sources know the same app, the first one's name and uninstaller are kept.
        /// </summary>
        public static IServiceCollection AddAppSources(this IServiceCollection services)
        {
            services.AddSingleton(HelperPrograms.OfThisApp);
            services.AddSingleton<IProcessOutput, SystemProcessOutput>();
            services.AddSingleton<IOculusEnvironment>(new OculusEnvironment(TextWriter.Null));
            services.AddSingleton<ITweakRegistry, TweakRegistry>();
            services.AddSingleton<ISteamEnvironment, SteamEnvironment>();
            services.AddSingleton<IPackageCatalog, PackageCatalog>();
            services.AddSingleton<IResourceStrings, ShellResourceStrings>();
            services.AddSingleton<IWindowsFeatures, WmiWindowsFeatures>();
            services.AddSingleton<IWindowsUpdateAgent, WindowsUpdateAgent>();

            services.AddSingleton<IAppSource, ChocolateySource>();
            services.AddSingleton<IAppSource, OculusSource>();
            services.AddSingleton<IAppSource, ScoopSource>();
            services.AddSingleton(BuiltInTweaks.Create());
            services.AddSingleton<IAppSource, TweakSource>();
            services.AddSingleton<IAppSource, SteamSource>();
            services.AddSingleton<IAppSource, StoreAppSource>();
            services.AddSingleton<IAppSource, WindowsFeatureSource>();

            return services.AddSingleton<IAppSource, WindowsUpdateSource>();
        }
    }
}
