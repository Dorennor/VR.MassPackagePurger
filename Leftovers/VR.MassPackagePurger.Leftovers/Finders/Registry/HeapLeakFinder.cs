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
    /// Programs Windows watched for memory leaks, a key per file name.
    /// </summary>
    internal sealed class HeapLeakFinder : ILeftoverFinder
    {
        private readonly string listKey;

        public HeapLeakFinder(string listKey)
        {
            this.listKey = listKey;
        }

        public static string DefaultKey => @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\RADAR\HeapLeakDetection\DiagnosedApplications";

        public LeftoverCategory Category => LeftoverCategory.HeapLeaks;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            using var key = RegistryPath.TryOpen(this.listKey);
            var names = (key?.GetSubKeyNames() ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);

            return app => app.Executables
                .Select(Path.GetFileName)
                .OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(names.Contains)
                .Select(name => this.Create(app, name));
        }

        private RegistryKeyLeftover Create(LeftoverApp app, string name)
        {
            var leftover = new RegistryKeyLeftover($"{this.listKey}\\{name}", app, this.Category);
            leftover.Score.Add(Scores.PointsToApp);

            return leftover;
        }
    }
}
