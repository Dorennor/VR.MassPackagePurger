/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): only the command line now; parsing, listing and
    uninstalling live in the VR.MassPackagePurger.Helpers.WindowsUpdate library (same commands, output and return codes).
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

using Klocman;

using VR.MassPackagePurger.Helpers.WindowsUpdate;
using VR.MassPackagePurger.Native.Errors;

namespace WinUpdateHelper
{
    /// <summary>
    ///     https://msdn.microsoft.com/en-us/library/windows/desktop/aa386065(v=vs.85).aspx
    ///
    ///     Commands
    ///     u[ninstall] UpdateID     - Uninstall an update
    ///     l[ist]                   - List updates
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                try { Console.OutputEncoding = Encoding.Unicode; }
                catch (IOException) { /*Old .NET v4 without support for unicode output*/ }

                var command = WindowsUpdateCommandLine.Parse(args);
                var manager = new WindowsUpdateManager(new WindowsUpdateAgent(), Console.Out);

                switch (command.Kind)
                {
                    case WindowsUpdateCommandKind.Uninstall:
                        manager.Uninstall(command.UpdateId);
                        break;

                    case WindowsUpdateCommandKind.List:
                        foreach (var update in manager.ListInstalled())
                            Console.WriteLine(HelperTools.KeyValueListToConsoleOutput(ToOutput(update)));
                        break;

                    default:
                        throw new ArgumentOutOfRangeException(nameof(args), command.Kind, null);
                }
            }
            catch (OperationCanceledException)
            {
                return ExitCodes.Cancelled;
            }
            catch (COMException ex)
            {
                LogWriter.WriteMessageToLog(ex.ToString());
                Console.WriteLine("Error: {0}", WindowsUpdateErrors.Describe(ex.ErrorCode));
                return ExitCodes.UnexpectedError;
            }
            catch (Exception ex)
            {
                LogWriter.WriteMessageToLog(ex.ToString());
                Console.WriteLine("Error: {0}", ex.Message);
                return ExitCodes.UnexpectedError;
            }
            return ExitCodes.Success;
        }

        /// <summary>
        /// The key / value lines the core's WindowsUpdateFactory reads (names and order as in BCU).
        /// </summary>
        private static List<KeyValuePair<string, object>> ToOutput(InstalledUpdate update)
        {
            return new List<KeyValuePair<string, object>>
            {
                new("UpdateID", update.UpdateId),
                new("RevisionNumber", update.RevisionNumber),

                new("Title", update.Title),
                new("IsUninstallable", update.IsUninstallable),

                new("SupportUrl", update.SupportUrl),

                new("MinDownloadSize", update.MinDownloadSize),
                new("MaxDownloadSize", update.MaxDownloadSize),
                new("LastDeploymentChangeTime", update.LastDeploymentChangeTime)
            };
        }
    }
}
