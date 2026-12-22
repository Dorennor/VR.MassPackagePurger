using System.Security;

using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// Publisher keys that hold nothing but the found ones, or nothing at all: the same as <see cref="EmptyFolders"/> for the registry.
    /// Only keys directly below SOFTWARE, never those of Windows.
    /// </summary>
    internal static class EmptyKeys
    {
        /// <param name="roots">SOFTWARE of the machine and the user.</param>
        public static IEnumerable<Leftover> Find(SearchContext context, IReadOnlyList<string> roots, IReadOnlyList<LeftoverApp> removed, IReadOnlyList<Leftover> found)
        {
            var software = roots.ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var app in removed)
            {
                var own = found.OfType<RegistryKeyLeftover>().Where(leftover => ReferenceEquals(leftover.App, app)).ToList();
                var known = own.Select(leftover => leftover.KeyPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var sure = own.Where(leftover => leftover.Score.Confidence >= LeftoverConfidence.Good)
                    .Select(leftover => leftover.KeyPath)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var parent in sure.Select(RegistryPath.GetParent).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (software.Contains(RegistryPath.GetParent(parent)) && known.Add(parent) && HoldsOnly(parent, sure))
                        yield return Create(context, app, parent);
                }

                if (app.Publisher.Length == 0 || app.Publisher.Contains('\\'))
                    continue;

                foreach (var key in roots.Select(root => $"{root}\\{app.Publisher}"))
                {
                    if (known.Add(key) && HoldsOnly(key, []))
                        yield return Create(context, app, key);
                }
            }
        }

        private static bool HoldsOnly(string path, HashSet<string> keys)
        {
            if (SoftwareKeyNode.IsOfWindows(RegistryPath.GetName(path)))
                return false;

            try
            {
                using var key = RegistryPath.Open(path);

                return key is { ValueCount: 0 } && key.GetSubKeyNames().All(name => keys.Contains($"{path}\\{name}"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            {
                return false;
            }
        }

        private static RegistryKeyLeftover Create(SearchContext context, LeftoverApp app, string path)
        {
            var leftover = new RegistryKeyLeftover(path, app, LeftoverCategory.Registry);
            leftover.Score.Add(Scores.AllSubfoldersMatched);
            context.Owners.RateOwner(app, leftover, [RegistryPath.GetName(path)]);

            return leftover;
        }
    }
}
