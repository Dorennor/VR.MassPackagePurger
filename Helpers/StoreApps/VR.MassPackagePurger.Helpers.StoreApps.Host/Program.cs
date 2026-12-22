/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): only the command line now; listing and removing live
    in the VR.MassPackagePurger.Helpers.StoreApps library (same commands, output and return codes).
*/

using System;
using System.IO;

using Klocman;

using VR.MassPackagePurger.Helpers.StoreApps;
using VR.MassPackagePurger.Native.Errors;

namespace StoreAppHelper
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 0)
                return ExitCodes.BadArguments;

            HelperTools.SetupEncoding();

            if (args.Length == 1 && string.Equals(args[0], @"/query", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var reader = new StoreAppReader(new PackageCatalog(), new ShellResourceStrings());
                    foreach (var app in reader.ReadApps(LogWriter.WriteExceptionToLog))
                        Console.WriteLine(HelperTools.ObjectToConsoleOutput(app));
                    return ExitCodes.Success;
                }
                catch (IOException ex)
                {
                    LogWriter.WriteExceptionToLog(ex);
                    return ErrorCodeText.GetCode(ex);
                }
                catch (Exception ex)
                {
                    LogWriter.WriteExceptionToLog(ex);
                    return ExitCodes.FunctionFailed;
                }
            }

            if (args.Length == 2 && string.Equals(args[0], @"/uninstall", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    new StoreAppUninstaller(new PackageCatalog(), Console.Out).Uninstall(args[1]);
                    return ExitCodes.Success;
                }
                catch (IOException ex)
                {
                    return ErrorCodeText.GetCode(ex);
                }
                catch (Exception ex)
                {
                    LogWriter.WriteExceptionToLog(ex);
                    return ExitCodes.FunctionFailed;
                }
            }

            return ExitCodes.BadArguments;
        }
    }
}
