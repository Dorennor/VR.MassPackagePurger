using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers.Search
{
    /// <summary>
    /// A folder that appeared when the app was installed is likelier its own.
    /// </summary>
    internal static class InstallTimes
    {
        private static readonly TimeSpan Window = TimeSpan.FromHours(1);

        public static void Rate(SearchContext context, IReadOnlyList<Leftover> items)
        {
            foreach (var group in items.OfType<FileSystemLeftover>().Where(item => item is { Kind: LeftoverKind.Folder, App.InstalledAt: not null }).GroupBy(item => item.App!))
            {
                var installedAt = group.Key.InstalledAt!.Value;

                // Apps set up or copied to a new PC together: the time says nothing about whose folder it is
                if (context.GetOthers(group.Key).Any(other => other.InstalledAt is { } time && (time - installedAt).Duration() < Window))
                    continue;

                foreach (var item in group)
                {
                    var age = item.Item.CreationTimeUtc - installedAt;

                    if (age >= TimeSpan.Zero && age < Window)
                        item.Score.Add(Scores.CreatedWithApp);
                }
            }
        }
    }
}
