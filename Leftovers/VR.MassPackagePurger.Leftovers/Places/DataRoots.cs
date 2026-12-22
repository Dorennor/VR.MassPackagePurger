using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// The data folders apps put theirs in.
    /// </summary>
    public sealed record DataRoots(string Roaming, string Local, string LocalLow, string Common)
    {
        public static DataRoots OfThisUser => new(WindowsFolders.AppData, WindowsFolders.LocalAppData,
            Path.Combine(WindowsFolders.UserProfile, "AppData", "LocalLow"), WindowsFolders.CommonAppData);
    }
}
