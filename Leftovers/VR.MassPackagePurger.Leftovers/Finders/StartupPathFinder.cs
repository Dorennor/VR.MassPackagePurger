using VR.MassPackagePurger.Common.Paths;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Leftovers.Search;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Startup.Tasks;

namespace VR.MassPackagePurger.Leftovers.Finders
{
    /// <summary>
    /// Services, scheduled tasks and other autostart entries that run a program from the app's folder, read anew: those the last
    /// scan didn't tie to the app.
    /// </summary>
    internal sealed class StartupPathFinder : ILeftoverFinder
    {
        private readonly IReadOnlyList<IStartupSource> sources;
        private readonly IScheduledTasks tasks;

        public StartupPathFinder(IEnumerable<IStartupSource> sources, IScheduledTasks tasks)
        {
            this.sources = [.. sources];
            this.tasks = tasks;
        }

        public LeftoverCategory Category => LeftoverCategory.Startup;

        public Func<LeftoverApp, IEnumerable<Leftover>> Prepare(SearchContext context)
        {
            var entries = this.sources.SelectMany(source => source.Read())
                .Concat(TaskEntrySource.CreateEntries(this.tasks, this.tasks.GetFolderTasks()))
                .Select(entry => KeyValuePair.Create(entry, FolderPath.Normalize(entry.CommandFilePath)))
                .Where(entry => entry.Value is not null)
                .ToList();

            return app =>
            {
                if (FolderPath.Normalize(app.InstallLocation) is not { } location)
                    return [];

                return entries.Where(entry => FolderPath.IsInside(location, entry.Value)).Select(entry => Create(context, app, entry.Key, entry.Value!));
            };
        }

        private static StartupLeftover Create(SearchContext context, LeftoverApp app, StartupEntry entry, string program)
        {
            var leftover = new StartupLeftover(entry, app);
            leftover.Score.Add(Scores.StartupMatched);

            if (context.IsPathOfOther(program, app))
                leftover.Score.Add(Scores.FolderStillUsed);

            return leftover;
        }
    }
}
