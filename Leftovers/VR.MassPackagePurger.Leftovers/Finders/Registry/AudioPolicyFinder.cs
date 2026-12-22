/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Common.RegistryKeys;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;

namespace VR.MassPackagePurger.Leftovers.Finders.Registry
{
    /// <summary>
    /// Volume settings of the app's programs. The default value of each key holds the program with its drive as a device:
    /// "...|\Device\HarddiskVolume3\Apps\Studio\app.exe%b...".
    /// </summary>
    internal sealed class AudioPolicyFinder : ILeftoverFinder
    {
        private readonly string storeKey;

        public AudioPolicyFinder(string storeKey)
        {
            this.storeKey = storeKey;
        }

        public static string DefaultKey => @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore";

        public LeftoverCategory Category => LeftoverCategory.AudioPolicy;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var programs = this.ReadPrograms();

            return app =>
            {
                if (FolderPath.Normalize(app.InstallLocation) is not { } location || Path.GetPathRoot(location) is not { } root)
                    return [];

                var folder = $"\\{location[root.Length..]}\\";

                return programs.Where(program => program.Value.Contains(folder, StringComparison.OrdinalIgnoreCase)).Select(program => this.Create(app, program.Key));
            };
        }

        private List<KeyValuePair<string, string>> ReadPrograms()
        {
            var programs = new List<KeyValuePair<string, string>>();
            using var store = RegistryPath.TryOpen(this.storeKey);

            foreach (var name in store?.GetSubKeyNames() ?? [])
            {
                var path = $"{this.storeKey}\\{name}";
                using var key = RegistryPath.TryOpen(path);

                if (key?.GetText(null) is { Length: > 0 } program)
                    programs.Add(new(path, program));
            }

            return programs;
        }

        private RegistryKeyLeftover Create(LeftoverApp app, string path)
        {
            var leftover = new RegistryKeyLeftover(path, app, this.Category);
            leftover.Score.Add(Scores.PointsToApp);

            return leftover;
        }
    }
}
