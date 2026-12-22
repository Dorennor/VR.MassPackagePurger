using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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
            services.AddSingleton<IStartupSource>(provider => new RunEntrySource(RunLocation.All, provider.GetRequiredService<ILogger<RunEntrySource>>()));
            services.AddSingleton<IStartupSource, TaskEntrySource>();
            services.AddSingleton<IStartupSource>(provider =>
                new BrowserHelperSource(BrowserHelperLocation.All, provider.GetRequiredService<ILogger<BrowserHelperSource>>()));
            services.AddSingleton<IStartupSource, ServiceEntrySource>();

            return services.AddSingleton<IStartupDefinitions, StartupDefinitions>();
        }
    }
}
