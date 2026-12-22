/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): only the command line now; parsing, reading and
    uninstalling live in the VR.MassPackagePurger.Helpers.Steam library (same commands, output and return codes).
*/

using System;
using System.IO;
using System.Reflection;
using System.Text;

using Klocman;

using VR.MassPackagePurger.Helpers.Steam;
using VR.MassPackagePurger.Native.Errors;

namespace SteamHelper
{
    internal static class Program
    {
        /// <summary>
        /// Return codes:
        /// 0 - The operation completed successfully.
        /// 59 - An unexpected network error occurred.
        /// 1223 - The operation was canceled by the user.
        ///
        /// Commands
        /// u[ninstall] [/s[ilent]] AppID     - Uninstall a Steam App
        /// i[nfo] AppID                      - Show information about a Steam App
        /// l[ist]                            - List all detected Steam App ID's
        /// l[ist] /i[nfo]                    - List information about all detected Steam Apps
        /// steam                             - Show Steam install location
        /// </summary>
        private static int Main(string[] args)
        {
            try
            {
                try { Console.OutputEncoding = Encoding.Unicode; }
                catch (IOException) { /*Old .NET v4 without support for unicode output*/ }

                var command = SteamCommandLine.Parse(args);
                var environment = new SteamEnvironment();
                var installation = SteamInstallation.Find(environment);

                switch (command.Kind)
                {
                    case SteamCommandKind.GetInfo:
                        var appInfo = SteamApps.FromAppId(installation, command.AppId);
                        foreach (var property in typeof(SteamAppInfo).GetProperties(BindingFlags.Public | BindingFlags.Instance))
                            Console.WriteLine("{0} - {1}", property.Name, property.GetValue(appInfo, null) ?? "N/A");
                        break;

                    case SteamCommandKind.Uninstall:
                        var uninstaller = new SteamUninstaller(environment, Console.Out);
                        uninstaller.Uninstall(SteamApps.FromAppId(installation, command.AppId), command.Silent, () => Console.KeyAvailable);
                        break;

                    case SteamCommandKind.List:
                        if (!command.Info)
                        {
                            foreach (var id in SteamApps.ListAppIds(installation))
                                Console.WriteLine(id);
                        }
                        else
                        {
                            foreach (var applicationInfo in SteamApps.ListApps(installation))
                                Console.WriteLine(HelperTools.ObjectToConsoleOutput(applicationInfo));
                        }
                        break;

                    case SteamCommandKind.SteamDir:
                        Console.WriteLine(installation.InstallationDirectory);
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(args), command.Kind, null);
                }
            }
            catch (OperationCanceledException)
            {
                return ExitCodes.Cancelled;
            }
            catch (FormatException ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                return ExitCodes.BadArguments;
            }
            catch (Exception ex)
            {
                LogWriter.WriteExceptionToLog(ex);
                return ExitCodes.UnexpectedError;
            }

            return ExitCodes.Success;
        }
    }
}
