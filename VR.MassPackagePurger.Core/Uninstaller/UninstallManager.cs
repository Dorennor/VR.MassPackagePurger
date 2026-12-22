/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the uninstaller's start info is built by
    CreateUninstallStartInfo, so tests can check the exact command without starting anything; processes are started through
    IProcessRunner; NSIS uninstallers always run as they are (no temp copy, no safe mode); an MSI registered with "change" (/I) is uninstalled with /X; msiexec commands come from VR.MassPackagePurger.Apps.
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

using Klocman.Extensions;
using Klocman.Tools;


using VR.MassPackagePurger.Common.Processes;

namespace UninstallTools.Uninstaller
{
    public static class UninstallManager
    {
        private const int SimulationDelay = 2500;

        /// <summary>
        ///     Rename the uninstaller entry by changing registry data. The entry is not refreshed in the process.
        /// </summary>
        public static bool Rename(this ApplicationUninstallerEntry entry, string newName)
        {
            if (string.IsNullOrEmpty(newName) || newName.ContainsAny(StringTools.InvalidPathChars))
                return false;

            using (var key = RegistryTools.OpenRegistryKey(entry.RegistryPath, true))
            {
                key.SetValue("DisplayName", newName);
            }
            return true;
        }

        /// <summary>
        ///     Uninstall multiple items in sequence. Items are uninstalled in order specified by the configuration.
        ///     This is a non-blocking method, a controller object is returned for monitoring of the task.
        ///     The task waits until an uninstaller fully exits before running the next one.
        /// </summary>
        /// <param name="targets">Uninstallers to run.</param>
        /// <param name="configuration">How the uninstallers should be ran.</param>
        /// <param name="processes">Starts and watches the uninstallers.</param>
        public static BulkUninstallTask CreateBulkUninstallTask(IReadOnlyList<BulkUninstallEntry> targets,
            BulkUninstallConfiguration configuration, IProcessRunner processes)
        {
            return new BulkUninstallTask(targets, configuration, processes);
        }

        /// <summary>
        ///     Start the default uninstaller with normal UI
        /// </summary>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        public static IRunningProcess RunUninstaller(this ApplicationUninstallerEntry entry, IProcessRunner processes)
        {
            return RunUninstaller(entry, processes, false, false);
        }

        /// <summary>
        ///     Start selected uninstaller type. If selected type is not available, fall back to the default.
        /// </summary>
        /// <param name="entry">Application to uninstall</param>
        /// <param name="processes">Starts the uninstaller.</param>
        /// <param name="silentIfAvailable">Choose quiet uninstaller if it's available.</param>
        /// <param name="simulate">If true, nothing will actually be uninstalled</param>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        public static IRunningProcess RunUninstaller(this ApplicationUninstallerEntry entry, IProcessRunner processes, bool silentIfAvailable, bool simulate)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            try
            {
                var startInfo = CreateUninstallStartInfo(entry, silentIfAvailable);

                if (simulate)
                {
                    Thread.Sleep(SimulationDelay);
                    if (Debugger.IsAttached && new Random().Next(0, 2) == 0)
                        throw new IOException("Random failure for debugging");
                    return null;
                }

                return processes.Start(startInfo);
            }
            catch (IOException)
            {
                throw;
            }
            catch (NoWayToUninstallException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }
        }

        /// <summary>
        ///     The process RunUninstaller starts for the entry: quiet if asked and available, else loud. Throws
        ///     NoWayToUninstallException when there is no uninstall command.
        /// </summary>
        internal static ProcessStartInfo CreateUninstallStartInfo(ApplicationUninstallerEntry entry, bool silentIfAvailable)
        {
            ProcessStartInfo startInfo = null;
            string fallBack = null;

            if (silentIfAvailable && entry.QuietUninstallPossible)
            {
                // Use supplied quiet uninstaller if any
                try
                {
                    startInfo = ProcessTools.SeparateArgsFromCommand(entry.QuietUninstallString).ToProcessStartInfo();
                    Debug.Assert(!startInfo.FileName.Contains(' ') || File.Exists(startInfo.FileName));
                    if (QuietUninstallerIsCLI(entry))
                    {
                        // Safe to minimize quiet command windows
                        startInfo.WindowStyle = ProcessWindowStyle.Minimized;
                    }
                }
                catch (FormatException)
                {
                    fallBack = entry.QuietUninstallString;
                }
            }
            else if (entry.UninstallPossible)
            {
                // Fall back to the non-quiet uninstaller
                try
                {
                    startInfo = ProcessTools.SeparateArgsFromCommand(GetLoudCommand(entry)).ToProcessStartInfo();
                    Debug.Assert(!startInfo.FileName.Contains(' ') || File.Exists(startInfo.FileName));
                }
                catch (FormatException)
                {
                    fallBack = entry.UninstallString;
                }
            }
            else
            {
                // Cant do shit, capt'n
                throw new NoWayToUninstallException();
            }

            if (fallBack != null)
                return new ProcessStartInfo(fallBack) { UseShellExecute = true };

            if (startInfo != null)
            {
                startInfo.UseShellExecute = true;
                return startInfo;
            }

            // Cant do shit, capt'n
            throw new NoWayToUninstallException();
        }

        /// <summary>
        ///     MSI products are usually registered with "MsiExec.exe /I{code}": the change / repair dialog. Without a dialog of
        ///     its own the package then does nothing and reports success. Windows' own "Uninstall" removes them, so /X is used.
        /// </summary>
        private static string GetLoudCommand(ApplicationUninstallerEntry entry)
        {
            if (entry.UninstallerKind != UninstallerType.Msiexec)
                return entry.UninstallString;

            return Regex.Replace(entry.UninstallString, @"^(\s*""?[^""]*msiexec(?:\.exe)?""?\s+)/I\s*(\{[0-9A-F-]{36}\}\s*)$", "$1/X$2", RegexOptions.IgnoreCase);
        }

        public static bool QuietUninstallerIsCLI(this ApplicationUninstallerEntry entry)
        {
            if (!entry.QuietUninstallPossible) return false;
            switch (entry.UninstallerKind)
            {
                case UninstallerType.PowerShell:
                case UninstallerType.Steam:
                case UninstallerType.WindowsFeature:
                case UninstallerType.WindowsUpdate:
                case UninstallerType.StoreApp:
                case UninstallerType.Oculus:
                    return true;

                default:
                    return entry.QuietUninstallString.StartsWith("cmd ", StringComparison.OrdinalIgnoreCase) ||
                        entry.QuietUninstallString.Contains("cmd.exe", StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        ///     Uninstall using msiexec in selected mode. If no guid is present nothing is done and -1 is returned.
        /// </summary>
        /// <param name="entry">Application to uninstall</param>
        /// <param name="mode">Mode of the MsiExec run.</param>
        /// <param name="simulate">If true, nothing will be actually uninstalled</param>
        /// <exception cref="IOException">Uninstaller returned error code.</exception>
        /// <exception cref="NoWayToUninstallException">There are no usable ways of uninstalling this entry </exception>
        /// <exception cref="FormatException">Exception while decoding or attempting to run the uninstaller command. </exception>
        public static int UninstallUsingMsi(this ApplicationUninstallerEntry entry, MsiUninstallModes mode,
            bool simulate)
        {
            try
            {
                var uninstallPath = GetMsiString(entry.BundleProviderKey, mode);
                if (string.IsNullOrEmpty(uninstallPath))
                    return -1;

                var startInfo = ProcessTools.SeparateArgsFromCommand(uninstallPath).ToProcessStartInfo();
                startInfo.UseShellExecute = false;
                if (simulate)
                {
                    Thread.Sleep(SimulationDelay);
                    return 0;
                }
                return startInfo.StartAndWait();
            }
            catch (IOException)
            {
                throw;
            }
            catch (NoWayToUninstallException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }
        }

        internal static string GetMsiString(Guid bundleProviderKey, MsiUninstallModes mode)
        {
            if (bundleProviderKey == Guid.Empty) return string.Empty;

            switch (mode)
            {
                case MsiUninstallModes.InstallModify:
                    return MsiCommands.GetModify(bundleProviderKey);

                case MsiUninstallModes.QuietUninstall:
                    return MsiCommands.GetQuietUninstall(bundleProviderKey);

                case MsiUninstallModes.Uninstall:
                    return MsiCommands.GetUninstall(bundleProviderKey);

                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, @"Unknown mode");
            }
        }

        public static int Modify(this ApplicationUninstallerEntry entry, bool simulate)
        {
            try
            {
                if (string.IsNullOrEmpty(entry.ModifyPath)) return -1;

                var startInfo = ProcessTools.SeparateArgsFromCommand(entry.ModifyPath).ToProcessStartInfo();
                startInfo.UseShellExecute = false;
                if (simulate)
                {
                    Thread.Sleep(SimulationDelay);
                    return 0;
                }
                return startInfo.StartAndWait();
            }
            catch (IOException)
            {
                throw;
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }
        }
    }
}