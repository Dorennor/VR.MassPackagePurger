namespace VR.MassPackagePurger.Models.Apps
{
    public enum InstallDateSource
    {
        Unknown,

        /// <summary>
        /// The InstallDate value the installer wrote (or BCU found), and it looks plausible.
        /// </summary>
        Reported,

        /// <summary>
        /// The reported date was missing or impossible (future, too old), so the creation time of the app's files was used.
        /// </summary>
        FileTime,
    }
}