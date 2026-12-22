/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Text.Json;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps.Details;
using VR.MassPackagePurger.Apps.Sources.Scoop.Json;
using VR.MassPackagePurger.Logging;

namespace VR.MassPackagePurger.Apps.Sources.Scoop
{
    /// <summary>
    /// The folder of an installed app: its programs are named by the manifest in "current".
    /// </summary>
    internal sealed class ScoopAppFolder
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

        private readonly string current;
        private readonly ScoopManifest manifest;
        private readonly ScoopPrograms? ofMachine;

        public ScoopAppFolder(string folder)
        {
            this.current = Path.Combine(folder, "current");
            this.manifest = this.ReadJson<ScoopManifest>("manifest.json") ?? new();
            var machine = this.ReadJson<ScoopInstall>("install.json")?.Architecture;

            if (machine is not null)
                this.ofMachine = this.manifest.Architecture?.GetValueOrDefault(machine);
        }

        public string? Homepage => this.manifest.Homepage;

        /// <summary>
        /// Files its shortcuts start, then its commands; the manifest lists the most important ones first.
        /// </summary>
        public IReadOnlyList<string> GetPrograms(string appName)
        {
            string[] programs = [.. Filter(this.GetShortcutTargets(), ".exe"), .. Filter(this.GetShortcutTargets(), ".cmd"), .. Filter(this.GetCommands(), ".exe", ".cmd")];

            if (programs.Length > 0)
                return [.. programs.Distinct(StringComparer.OrdinalIgnoreCase)];

            return this.FindPrograms(appName);
        }

        public IEnumerable<string> GetIconFiles()
        {
            return Filter(this.GetShortcutTargets(), ".ico").Concat(Filter(this.GetShortcutTargets(), ".exe"));
        }

        /// <summary>
        /// Only in the current version: the folder next to it may hold old ones.
        /// </summary>
        private IReadOnlyList<string> FindPrograms(string appName)
        {
            var folder = this.current;

            if ((this.ofMachine?.EnvAddPath ?? this.manifest.EnvAddPath) is [var first, ..])
                folder = Path.Combine(folder, first);

            if (!Directory.Exists(folder))
                return [];

            try
            {
                return [.. ProgramRanking.Sort(ProgramFolder.Scan(new(folder)).Programs, appName).Select(file => file.FullName)];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return [];
            }
        }

        private IEnumerable<string> GetShortcutTargets()
        {
            var shortcuts = this.ofMachine?.Shortcuts ?? this.manifest.Shortcuts ?? [];

            return this.GetFiles(shortcuts.Where(shortcut => shortcut.Length > 0).Select(shortcut => shortcut[0]));
        }

        private IEnumerable<string> GetCommands()
        {
            return this.GetFiles(this.ofMachine?.Bin ?? this.manifest.Bin ?? []);
        }

        private IEnumerable<string> GetFiles(IEnumerable<string> names)
        {
            return names.Select(name => Path.GetFullPath(Path.Combine(this.current, name))).Where(File.Exists);
        }

        private static IEnumerable<string> Filter(IEnumerable<string> files, params string[] extensions)
        {
            return files.Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase));
        }

        private T? ReadJson<T>(string name)
            where T : class
        {
            var path = Path.Combine(this.current, name);

            if (!File.Exists(path))
                return null;

            try
            {
                return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                AppLog.For(typeof(ScoopAppFolder)).LogWarning("{File} can't be read: {Reason}", path, ex.Message);

                return null;
            }
        }
    }
}
