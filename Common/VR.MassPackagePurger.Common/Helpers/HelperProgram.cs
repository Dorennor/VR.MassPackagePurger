/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Errors;

namespace VR.MassPackagePurger.Common.Helpers
{
    /// <summary>
    /// What the helper programs have in common: they uninstall one thing, tell how it went with their exit code, and keep
    /// what went wrong in the app's log.
    /// </summary>
    public static class HelperProgram
    {
        /// <returns>The exit code (<see cref="ExitCodes"/>, or the code Windows gave for the problem).</returns>
        public static int Run(IReadOnlyList<string> args, Action<HelperCommand> uninstall)
        {
            Console.OutputEncoding = Encoding.Unicode;
            AppLogging.StartForHelper();

            try
            {
                uninstall(HelperCommand.Parse(args));

                return ExitCodes.Success;
            }
            catch (OperationCanceledException)
            {
                return ExitCodes.Cancelled;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                Log(ex);

                return GetExitCode(ex);
            }
        }

        public static void Log(Exception error)
        {
            AppLog.For(typeof(HelperProgram)).LogError(error, "The helper program had a problem");
        }

        private static int GetExitCode(Exception error)
        {
            if (error is FormatException)
                return ExitCodes.BadArguments;

            if (error is IOException)
                return ErrorCodeText.GetCode(error);

            return ExitCodes.FunctionFailed;
        }
    }
}
