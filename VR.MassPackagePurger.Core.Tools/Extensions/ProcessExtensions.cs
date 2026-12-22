/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): child processes come from a system snapshot (VR.MassPackagePurger.Native) instead of WMI, only those younger than their parent.
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Text;

using VR.MassPackagePurger.Native.Processes;

namespace Klocman.Extensions
{
    public static class ProcessExtensions
    {
        public static IEnumerable<Process> GetChildProcesses(this Process process)
        {
            if (process == null) throw new ArgumentNullException(nameof(process));

            return ProcessTree.GetStartTime(process) is { } startedAt ? process.GetChildProcesses(startedAt) : [];
        }

        /// <summary>
        ///     For a process that may have ended since: its start time can't be read any more then.
        /// </summary>
        public static IEnumerable<Process> GetChildProcesses(this Process process, DateTime startedAt)
        {
            var results = new List<Process>();
            foreach (var id in ProcessTree.GetChildIds(process.Id, startedAt))
            {
                try
                {
                    results.Add(Process.GetProcessById(id));
                }
                catch (ArgumentException)
                {
                    // Process exited by now
                }
            }

            return results;
        }

        public static string GetCommandLine(this Process process)
        {
            if (process == null) throw new ArgumentNullException(nameof(process));
            if (process.MainModule?.FileName == null) throw new ArgumentException("null MainModule");

            var commandLine = new StringBuilder(process.MainModule.FileName);

            commandLine.Append(' ');
            using (var searcher = new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE ProcessId = " + process.Id))
            {
                foreach (var @object in searcher.Get())
                {
                    commandLine.Append(@object["CommandLine"]);
                    commandLine.Append(' ');
                }
            }

            return commandLine.ToString();
        }

        /// <summary>
        ///     Stop the proces and optionally all of its child processes immidiately. Only the main process can throw exceptions.
        /// </summary>
        public static void Kill(this Process pr, bool killChildren)
        {
            if (killChildren)
            {
                foreach (var cp in pr.GetChildProcesses())
                {
                    try
                    {
                        cp.Kill();
                    }
                    catch
                    {
                        // Ignore failures, the process probably ended
                    }
                }
            }
            pr.Kill();
        }

        public static Process Start(this ProcessStartInfo startInfo)
        {
            return Process.Start(startInfo);
        }

        /// <summary>
        ///     Start a new process using Process.Start,
        ///     but don't return until this process and all of its child processes end.
        /// </summary>
        /// <returns>Exit code returned by the main process</returns>
        public static int StartAndWait(this ProcessStartInfo startInfo)
        {
            var uninstaller = Process.Start(startInfo);
            if (uninstaller == null) return -1;
            uninstaller.WaitForExit();
            while (true)
            {
                var children = uninstaller.GetChildProcesses();
                var processes = children as IList<Process> ?? children.ToList();
                if (processes.Any())
                    processes.First().WaitForExit(1000);
                else
                    break;
            }
            return uninstaller.ExitCode;
        }
    }
}