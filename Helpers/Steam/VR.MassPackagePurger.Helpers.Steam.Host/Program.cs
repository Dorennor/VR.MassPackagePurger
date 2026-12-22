using System.Globalization;

using VR.MassPackagePurger.Common.Helpers;
using VR.MassPackagePurger.Helpers.Steam;

namespace VR.MassPackagePurger.Helpers.Steam.Host
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return HelperProgram.Run(args, command =>
            {
                if (!int.TryParse(command.Id, NumberStyles.None, CultureInfo.InvariantCulture, out var appId))
                    throw new FormatException("Not a Steam app id: " + command.Id);

                var environment = new SteamEnvironment();
                var app = SteamApps.FromAppId(SteamInstallation.Find(environment), appId);
                new SteamUninstaller(environment, Console.Out).Uninstall(app, command.IsQuiet, () => Console.KeyAvailable);
            });
        }
    }
}
