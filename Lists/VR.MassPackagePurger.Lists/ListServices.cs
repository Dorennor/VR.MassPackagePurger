using Microsoft.Extensions.DependencyInjection;

using VR.MassPackagePurger.Interfaces.Lists;

namespace VR.MassPackagePurger.Lists
{
    public static class ListServices
    {
        public static IServiceCollection AddLists(this IServiceCollection services)
        {
            return services.AddSingleton<IUninstallListService, UninstallListService>();
        }
    }
}
