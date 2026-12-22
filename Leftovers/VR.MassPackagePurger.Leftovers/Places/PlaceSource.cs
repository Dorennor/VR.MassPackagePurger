namespace VR.MassPackagePurger.Leftovers.Places
{
    public enum PlaceSource
    {
        /// <summary>
        /// The app's own files say where it keeps its data.
        /// </summary>
        App,

        /// <summary>
        /// The installer wrote down that it made it.
        /// </summary>
        Installer,

        /// <summary>
        /// The usual place for the company and product named in the app's programs.
        /// </summary>
        Programs,

        /// <summary>
        /// The list of game saves.
        /// </summary>
        SaveList,
    }
}
