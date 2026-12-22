namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// Finds out from an app's files where it keeps its data. Has to run while the app is still installed; only reads.
    /// </summary>
    public interface IAppPlaces
    {
        IReadOnlyList<AppPlace> Read(LeftoverApp app);

        /// <summary>
        /// Only what is quick to find: for the many apps that stay installed.
        /// </summary>
        IReadOnlyList<AppPlace> ReadData(LeftoverApp app);
    }
}
