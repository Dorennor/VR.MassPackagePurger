/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Diagnostics;
using System.Text;

using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Common.RegistryKeys
{
    /// <summary>
    /// Backups of registry keys as .reg files, which Windows can import with a double click.
    /// </summary>
    public static class RegistryFile
    {
        private const int TimeoutMilliseconds = 50_000;

        /// <summary>
        /// Writes the keys that exist, with everything in them, to one file.
        /// </summary>
        /// <returns>False when none of them exists: no file is written.</returns>
        /// <exception cref="IOException">A key could not be read or the file not be written.</exception>
        public static bool Export(string fileName, IEnumerable<string> paths)
        {
            var lines = new List<string>();

            foreach (var path in paths.Where(Exists))
            {
                var exported = Export(path);

                // The first line is the header, once per file.
                if (lines.Count == 0)
                    lines.AddRange(exported);
                else
                    lines.AddRange(exported.Skip(1));
            }

            if (lines.Count == 0)
                return false;

            File.WriteAllLines(fileName, lines, Encoding.Unicode);

            return true;
        }

        private static bool Exists(string path)
        {
            using var key = RegistryPath.TryOpen(path);

            return key is not null;
        }

        private static string[] Export(string path)
        {
            var file = Path.GetTempFileName();

            try
            {
                var start = new ProcessStartInfo(Path.Combine(WindowsFolders.SystemDirectory, "reg.exe"), ["export", path, file, "/y"])
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var process = Process.Start(start) ?? throw new IOException("reg.exe did not start.");

                if (!process.WaitForExit(TimeoutMilliseconds))
                {
                    process.Kill();

                    throw new IOException("The registry export takes too long: " + path);
                }

                if (process.ExitCode != 0)
                    throw new IOException("The registry export failed: " + path);

                return File.ReadAllLines(file, Encoding.Unicode);
            }
            finally
            {
                File.Delete(file);
            }
        }
    }
}
