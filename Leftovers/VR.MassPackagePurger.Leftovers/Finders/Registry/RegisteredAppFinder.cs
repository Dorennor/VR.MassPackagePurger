/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// The app in "Default apps": a value under RegisteredApplications and the key it points to.
    /// </summary>
    internal sealed class RegisteredAppFinder : ILeftoverFinder
    {
        private const string ListKey = @"Software\RegisteredApplications";
        private const string CapabilitiesSuffix = @"\Capabilities";
        private const string PackagesPart = @"\Packages\";
        private const string StoreValuePrefix = "App";
        private const int StoreValueLength = 36;

        private readonly IReadOnlyList<string> roots;

        /// <param name="roots">Keys that hold a "Software" key; the values' paths start there.</param>
        public RegisteredAppFinder(IReadOnlyList<string> roots)
        {
            this.roots = roots;
        }

        public static IReadOnlyList<string> DefaultRoots => ["HKEY_CURRENT_USER", "HKEY_LOCAL_MACHINE"];

        public LeftoverCategory Category => LeftoverCategory.RegisteredApps;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var values = this.roots.SelectMany(ReadValues).ToList();

            return app => values.SelectMany(value =>
            {
                if (value.PackageKey is not null)
                    return this.FindPackage(app, value);

                if (app.Installer != InstallerKind.StoreApp)
                    return this.FindProgram(app, value);

                return [];
            });
        }

        private static IReadOnlyList<RegisteredValue> ReadValues(string root)
        {
            var listKey = $"{root}\\{ListKey}";
            using var key = RegistryPath.TryOpen(listKey);

            if (key is null)
                return [];

            var values = new List<RegisteredValue>();

            foreach (var name in key.GetValueNames())
            {
                var target = key.GetText(name)?.Trim('\\', ' ', '"', '\'');

                if (!string.IsNullOrEmpty(target))
                    values.Add(new(listKey, name, $"{root}\\{target}", GetPackageKey(name, $"{root}\\{target}")));
            }

            return values;
        }

        /// <summary>
        /// Store apps are registered as "App" with 33 random letters, below ...\Packages\(package name).
        /// </summary>
        private static string? GetPackageKey(string valueName, string target)
        {
            if (valueName.Length != StoreValueLength || !valueName.StartsWith(StoreValuePrefix, StringComparison.Ordinal))
                return null;

            var start = target.LastIndexOf(PackagesPart, StringComparison.OrdinalIgnoreCase);

            if (start < 0)
                return null;

            var end = target.IndexOf('\\', start + PackagesPart.Length);

            if (end < 0)
                return null;

            return target[..end];
        }

        private IEnumerable<Leftover> FindPackage(LeftoverApp app, RegisteredValue value)
        {
            // "Contoso.Studio_1.2.0.0_x64__8wekyb3d8bbwe"
            var package = RegistryPath.GetName(value.PackageKey!).Split('_')[0];

            if (!package.Equals(app.StoreAppId, StringComparison.OrdinalIgnoreCase))
                yield break;

            yield return this.CreateValue(app, value, [Scores.PointsToApp]);
            yield return this.CreateKey(app, value.PackageKey!, [Scores.PointsToApp, Scores.StoreApp]);
        }

        private IEnumerable<Leftover> FindProgram(LeftoverApp app, RegisteredValue value)
        {
            var records = NameScorer.Score(app, value.Name);

            if (records.Count == 0)
                yield break;

            yield return this.CreateValue(app, value, records);

            if (!value.Target.EndsWith(CapabilitiesSuffix, StringComparison.OrdinalIgnoreCase))
                yield break;

            yield return this.CreateKey(app, value.Target, records);

            var owner = RegistryPath.GetParent(value.Target);
            var ownerRecords = NameScorer.Score(app, RegistryPath.GetName(owner));

            if (ownerRecords.Count > 0)
                yield return this.CreateKey(app, owner, ownerRecords);
        }

        private RegistryValueLeftover CreateValue(LeftoverApp app, RegisteredValue value, IEnumerable<ScoreRecord> records)
        {
            var leftover = new RegistryValueLeftover(value.ListKey, value.Name, app, this.Category);
            leftover.Score.Add(records);

            return leftover;
        }

        private RegistryKeyLeftover CreateKey(LeftoverApp app, string path, IEnumerable<ScoreRecord> records)
        {
            var leftover = new RegistryKeyLeftover(path, app, this.Category);
            leftover.Score.Add(records);

            return leftover;
        }

        /// <param name="PackageKey">The Store app's own key, null for other programs.</param>
        private sealed record RegisteredValue(string ListKey, string Name, string Target, string? PackageKey);
    }
}
