using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Apps.Sources;

namespace VR.MassPackagePurger.Apps.Scanning
{
    public static class AppScanServices
    {
        /// <summary>
        /// The app scan with all its sources. Needs the startup services.
        /// </summary>
        public static IServiceCollection AddAppScan(this IServiceCollection services)
        {
            return services.AddAppSources().AddSingleton<IAppScanner, AppScanner>();
        }
    }
}
