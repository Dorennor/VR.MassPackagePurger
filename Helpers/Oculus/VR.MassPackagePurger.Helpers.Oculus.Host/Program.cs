/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): only the command line now; listing and removing live
    in the VR.MassPackagePurger.Helpers.Oculus library (same commands, output and return codes, except that a removal that
    could not delete everything returns an error; BCU returned success for access denied).
*/

using System;
using System.IO;

using Klocman;

using VR.MassPackagePurger.Helpers.Oculus;
using VR.MassPackagePurger.Native.Errors;

namespace OculusHelper
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0)
                return ExitCodes.BadArguments;

            HelperTools.SetupEncoding();

            var manager = new OculusManager(new OculusEnvironment(Console.Out), Console.Out);

            if (args.Length == 1 && string.Equals(args[0], @"/query", StringComparison.OrdinalIgnoreCase))
                try
                {
                    foreach (var app in manager.QueryApps(LogWriter.WriteExceptionToLog))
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

            if (args.Length == 2 && string.Equals(args[0], @"/uninstall", StringComparison.OrdinalIgnoreCase))
                try
                {
                    manager.RemoveApp(args[1], LogWriter.WriteExceptionToLog);
                    return ExitCodes.Success;
                }
                catch (IOException ex)
                {
                    return ErrorCodeText.GetCode(ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogWriter.WriteExceptionToLog(ex);
                    return ExitCodes.FunctionFailed;
                }
                catch (Exception ex)
                {
                    // As in BCU: an unknown app is logged and reported as done.
                    LogWriter.WriteExceptionToLog(ex);
                    return ExitCodes.Success;
                }

            return ExitCodes.BadArguments;
        }
    }
}
