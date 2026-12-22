using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Startup.BrowserHelpers;
using VR.MassPackagePurger.Startup.RunEntries;
using VR.MassPackagePurger.Startup.Tasks;
using VR.MassPackagePurger.Startup.WindowsServices;

namespace VR.MassPackagePurger.Startup
{
    public static class StartupServices
    {
        public static IServiceCollection AddStartup(this IServiceCollection services)
        {
            services.AddSingleton<IScheduledTasks, ScheduledTasks>();
            services.AddSingleton<IServiceManager, ServiceManager>();
            services.AddSingleton<IStartupSource>(new RunEntrySource(RunLocation.All));
            services.AddSingleton<IStartupSource, TaskEntrySource>();
            services.AddSingleton<IStartupSource>(new BrowserHelperSource(BrowserHelperLocation.All));
            services.AddSingleton<IStartupSource, ServiceEntrySource>();

            return services.AddSingleton<IStartupDefinitions, StartupDefinitions>();
        }
    }
}
