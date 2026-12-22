using Microsoft.Win32;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// File types and context menu entries that start a program from the app's folder.
    /// </summary>
    internal sealed class ShellCommandFinder : ILeftoverFinder
    {
        /// <summary>
        /// Every program adds its entries here, so only the entry itself is the app's.
        /// </summary>
        private static readonly string[] SharedTypes =
        [
            "*", "AllFilesystemObjects", "Directory", @"Directory\Background", "Folder", "Drive", "DesktopBackground", "LibraryFolder", "Unknown",
        ];

        /// <summary>
        /// Keys that hold types themselves.
        /// </summary>
        private static readonly string[] TypeLists = ["Applications", "SystemFileAssociations"];

        /// <summary>
        /// Large lists of something else.
        /// </summary>
        private static readonly string[] SkippedKeys = ["CLSID", "Interface", "TypeLib", "WOW6432Node", "AppID", "Installer", "Local Settings", "VirtualStore", "Record"];

        private readonly IReadOnlyList<string> roots;

        public ShellCommandFinder(IReadOnlyList<string> roots)
        {
            this.roots = roots;
        }

        public static IReadOnlyList<string> DefaultRoots => [@"HKEY_LOCAL_MACHINE\SOFTWARE\Classes", @"HKEY_CURRENT_USER\SOFTWARE\Classes"];

        public LeftoverCategory Category => LeftoverCategory.RegisteredApps;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var types = this.roots.SelectMany(GetTypes).Select(ReadType).OfType<ShellType>().ToList();

            return app =>
            {
                if (FolderPath.Normalize(app.InstallLocation) is not { } location)
                    return [];

                return types.SelectMany(type => this.Find(context, app, location, type));
            };
        }

        private static IEnumerable<(string Path, bool IsShared)> GetTypes(string root)
        {
            using var key = RegistryPath.TryOpen(root);

            foreach (var name in key?.GetSubKeyNames() ?? [])
            {
                if (SkippedKeys.Contains(name, StringComparer.OrdinalIgnoreCase))
                    continue;

                if (!TypeLists.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    yield return ($"{root}\\{name}", name.StartsWith('.') || SharedTypes.Contains(name, StringComparer.OrdinalIgnoreCase));

                    continue;
                }

                using var list = RegistryPath.TryOpen($"{root}\\{name}");

                foreach (var type in list?.GetSubKeyNames() ?? [])
                    yield return ($"{root}\\{name}\\{type}", !name.Equals("Applications", StringComparison.OrdinalIgnoreCase));
            }

            yield return ($@"{root}\Directory\Background", true);
        }

        private static ShellType? ReadType((string Path, bool IsShared) type)
        {
            using var shell = RegistryPath.TryOpen(type.Path + @"\shell");

            if (shell is null)
                return null;

            var verbs = new List<ShellVerb>();

            foreach (var name in shell.GetSubKeyNames())
            {
                using var command = shell.OpenSubKey($@"{name}\command");

                verbs.Add(new($@"{type.Path}\shell\{name}", GetProgram(command)));
            }

            if (verbs.TrueForAll(verb => verb.Program is null))
                return null;

            return new(type.Path, type.IsShared, verbs);
        }

        private static string? GetProgram(RegistryKey? command)
        {
            if (command?.GetText(null) is { Length: > 0 } text && ProgramCommand.TryParse(text, out var parsed))
                return FolderPath.Normalize(parsed.FileName);

            return null;
        }

        private IEnumerable<Leftover> Find(SearchContext context, LeftoverApp app, string location, ShellType type)
        {
            var own = type.Verbs.Where(verb => verb.Program is not null && FolderPath.IsInside(location, verb.Program)).ToList();

            if (own.Count == 0)
                yield break;

            if (!type.IsShared && own.Count == type.Verbs.Count)
            {
                yield return this.Create(context, app, type.Path, own);

                yield break;
            }

            foreach (var verb in own)
                yield return this.Create(context, app, verb.Path, [verb]);
        }

        private RegistryKeyLeftover Create(SearchContext context, LeftoverApp app, string path, IReadOnlyList<ShellVerb> verbs)
        {
            var leftover = new RegistryKeyLeftover(path, app, this.Category);
            leftover.Score.Add(Scores.PointsToApp);

            if (verbs.Any(verb => context.IsPathOfOther(verb.Program, app)))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }

        private sealed record ShellType(string Path, bool IsShared, List<ShellVerb> Verbs);

        /// <param name="Program">Normalized path; null when the entry starts no program.</param>
        private sealed record ShellVerb(string Path, string? Program);
    }
}
