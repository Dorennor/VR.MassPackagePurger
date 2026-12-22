/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): unused members deleted; Windows is called through VR.MassPackagePurger.Native.
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

using Klocman.Tools;

using VR.MassPackagePurger.Native.Shell;

namespace Klocman.IO
{
    public static class DismTools
    {
        public static readonly string DismFullPath = Path.Combine(WindowsFolders.SystemDirectory,
            "Dism.exe");

        /// <summary>
        /// Get a list of feature names and their status (true for enabled)
        /// </summary>
        public static IEnumerable<KeyValuePair<string, bool>> GetWindowsFeatures()
        {
            var output = RunDismCommand("/english /format:list /online /get-features");

            var results = new List<KeyValuePair<string, bool>>();
            string storedFeatureName = null;

            foreach (var line in output.Split(StringTools.NewLineChars.ToArray(), StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.StartsWith("Feature Name", StringComparison.Ordinal))
                {
                    storedFeatureName = line.Substring(line.IndexOf(':') + 2);
                }
                else if (line.StartsWith("State", StringComparison.Ordinal))
                {
                    if (storedFeatureName == null)
                        throw new InvalidDataException("Dism output has invalid format");

                    var isEnabled = line.Substring(line.IndexOf(':') + 1)
                        .TrimStart()
                        .Equals("Enabled", StringComparison.InvariantCultureIgnoreCase);
                    results.Add(new KeyValuePair<string, bool>(storedFeatureName, isEnabled));
                    storedFeatureName = null;
                }
            }

            return results;
        }

        private static string RunDismCommand(string command)
        {
            var psi = new ProcessStartInfo(DismFullPath, command)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.GetEncoding(850)
            };

            var process = Process.Start(psi);

            Debug.Assert(process != null);
            var output = process.StandardOutput.ReadToEnd();

            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                var code = process.ExitCode.ToString();
                var index = output.IndexOf(code, StringComparison.InvariantCulture);
                throw new IOException("Dism returned error code " + code,
                    new Exception(index > 0 ? output.Substring(index + code.Length).Trim() : output));
            }
            return output;
        }

        public static string GetDismUninstallString(string featureName, bool silent)
        {
            return string.Format("Dism.exe /norestart {1}/online /disable-feature /featurename=\"{0}\"",
                featureName, silent ? "/quiet " : string.Empty);
        }
    }
}