namespace VR.MassPackagePurger.Interfaces.Leftovers
{
    /// <summary>
    /// Downloads the public list of game saves.
    /// </summary>
    public interface ISaveListUpdater
    {
        /// <summary>
        /// Gets a new list when there is none or it is a week old. Nothing about this PC is sent. Never fails: the old list stays.
        /// </summary>
        Task UpdateAsync(CancellationToken cancellationToken);
    }
}
