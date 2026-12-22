/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.Json;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Sources.Scoop.Json;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Apps.Sources.Scoop
{
    /// <summary>
    /// Scoop's folders: from its command on the PATH or the SCOOP variables, overridden by its config.json.
    /// </summary>
    internal static class ScoopFinder
    {
        private const string ScriptInFolder = @"shims\scoop.ps1";

        public static ScoopInstallation? Find()
        {
            var profile = WindowsFolders.UserProfile;
            var folder = FindByCommand() ?? GetVariable("SCOOP") ?? Path.Combine(profile, "scoop");
            var globalFolder = GetVariable("SCOOP_GLOBAL") ?? Path.Combine(WindowsFolders.CommonAppData, "scoop");

            var config = ReadConfig(Path.Combine(folder, "config.json")) ?? ReadConfig(Path.Combine(profile, @".config\scoop\config.json"));
            folder = GetFullPath(config?.RootPath) ?? folder;
            globalFolder = GetFullPath(config?.GlobalPath) ?? globalFolder;

            var script = Path.Combine(folder, ScriptInFolder);

            if (!File.Exists(script))
                return null;

            var powerShell = ProgramFinder.Find("powershell.exe") ?? throw new FileNotFoundException("Scoop is installed, but PowerShell was not found.");

            return new(folder, globalFolder, script, powerShell);
        }

        private static string? FindByCommand()
        {
            foreach (var command in new[] { "scoop.cmd", "scoop.ps1" })
            {
                // <folder>\shims\scoop.cmd
                var folder = Path.GetDirectoryName(Path.GetDirectoryName(ProgramFinder.Find(command)));

                if (!string.IsNullOrEmpty(folder) && File.Exists(Path.Combine(folder, ScriptInFolder)))
                    return folder;
            }

            return null;
        }

        private static string? GetVariable(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);

            if (string.IsNullOrWhiteSpace(value))
                return null;

            return value;
        }

        private static string? GetFullPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            return Path.GetFullPath(Environment.ExpandEnvironmentVariables(path));
        }

        private static ScoopConfig? ReadConfig(string path)
        {
            if (!File.Exists(path))
                return null;

            try
            {
                return JsonSerializer.Deserialize<ScoopConfig>(File.ReadAllText(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                AppLog.For(typeof(ScoopFinder)).LogWarning("{File} can't be read: {Reason}", path, ex.Message);

                return null;
            }
        }
    }
}
