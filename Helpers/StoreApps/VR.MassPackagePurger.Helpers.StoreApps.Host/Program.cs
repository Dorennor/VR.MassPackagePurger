using VR.MassPackagePurger.Common.Helpers;
using VR.MassPackagePurger.Helpers.StoreApps;

namespace VR.MassPackagePurger.Helpers.StoreApps.Host
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return HelperProgram.Run(args, command => new StoreAppUninstaller(new PackageCatalog(), Console.Out).Uninstall(command.Id));
        }
    }
}
