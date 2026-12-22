using VR.MassPackagePurger.Leftovers.Places;

namespace VR.MassPackagePurger.Leftovers.Saves
{
    /// <summary>
    /// Where games keep their saves and settings, from a downloaded list.
    /// </summary>
    public interface ISaveList
    {
        /// <param name="file">The list; without it nothing is known.</param>
        /// <returns>The places that exist, for the apps the list has.</returns>
        IReadOnlyDictionary<LeftoverApp, IReadOnlyList<AppPlace>> FindPlaces(string file, IReadOnlyList<LeftoverApp> apps);
    }
}
