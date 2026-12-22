namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// Only looks; nothing is changed.
    /// </summary>
    public interface ILeftoverSearch
    {
        /// <param name="removed">The apps to look for leftovers of.</param>
        /// <param name="installed">The apps that stay: what they use scores lower.</param>
        /// <param name="programFiles">Program folders the user added to those of Windows.</param>
        IReadOnlyList<Leftover> Find(IReadOnlyList<LeftoverApp> removed, IReadOnlyList<LeftoverApp> installed, IReadOnlyList<string> programFiles,
            Action<SearchProgress>? progress, CancellationToken cancellationToken);

        /// <summary>
        /// Folders in the chosen places that belong to no installed app.
        /// </summary>
        IReadOnlyList<Leftover> FindOrphans(IReadOnlyList<LeftoverApp> installed, OrphanLocations locations, IReadOnlyList<string> programFiles,
            CancellationToken cancellationToken);
    }
}
