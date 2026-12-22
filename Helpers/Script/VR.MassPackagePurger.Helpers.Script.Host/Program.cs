/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): only the command line now; the tweaks live in the
    VR.MassPackagePurger.Helpers.Script library (same commands, output and return codes).
*/

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

using Klocman;

using VR.MassPackagePurger.Helpers.Script;
using VR.MassPackagePurger.Native.Errors;

namespace ScriptHelper
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            HelperTools.SetupEncoding();

            try
            {
                var command = ScriptCommandLine.Parse(args);
                var manager = new TweakManager(new TweakRegistry(), Console.Out, BuiltInTweaks.Create());

                switch (command.Kind)
                {
                    case ScriptCommandKind.Uninstall:
                        manager.Uninstall(command.TweakId);
                        break;

                    case ScriptCommandKind.List:
                        var helperPath = Path.Combine(AppContext.BaseDirectory, "ScriptHelper.exe");
                        foreach (var fields in manager.ListPresent(helperPath, LogWriter.WriteExceptionToLog))
                        {
                            var converted = fields.Select(x => new KeyValuePair<string, object>(x.Key, x.Value)).ToList();
                            Console.WriteLine(HelperTools.KeyValueListToConsoleOutput(converted));
                        }
                        break;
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
