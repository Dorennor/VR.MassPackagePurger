/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// What Windows noted to start the app's programs faster: "APP.EXE-1A2B3C4D.pf".
    /// </summary>
    internal sealed class PrefetchFinder : ILeftoverFinder
    {
        private readonly string folder;

        public PrefetchFinder(string folder)
        {
            this.folder = folder;
        }

        public static string DefaultFolder => Path.Combine(WindowsFolders.WindowsDirectory, "Prefetch");

        public LeftoverCategory Category => LeftoverCategory.Prefetch;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var files = this.ReadFiles();
            var users = context.Installed
                .SelectMany(app => GetProgramNames(app).Select(name => new KeyValuePair<string, LeftoverApp>(name, app)))
                .ToLookup(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);

            return app => GetProgramNames(app).SelectMany(name => files[name].Select(file => this.Create(app, file, users[name])));
        }

        private static IEnumerable<string> GetProgramNames(LeftoverApp app)
        {
            return app.Executables.Select(Path.GetFileName).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private FileSystemLeftover Create(LeftoverApp app, string file, IEnumerable<LeftoverApp> users)
        {
            var leftover = new FileSystemLeftover(new FileInfo(file), app, this.Category);
            leftover.Score.Add(Scores.PointsToApp);

            if (users.Any(user => !ReferenceEquals(user, app)))
                leftover.Score.Add(Scores.NameStillUsed);

            return leftover;
        }

        private ILookup<string, string> ReadFiles()
        {
            var options = new EnumerationOptions { IgnoreInaccessible = true };
            string[] files = [];

            // Only administrators may read the folder
            if (Directory.Exists(this.folder))
                files = Directory.GetFiles(this.folder, "*.exe-*.pf", options);

            return files.ToLookup(GetProgramName, StringComparer.OrdinalIgnoreCase);
        }

        private static string GetProgramName(string file)
        {
            var name = Path.GetFileName(file);

            return name[..name.LastIndexOf('-')];
        }
    }
}
