namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// Where the orphaned-folder search looks (BCU searches Program Files only).
    /// </summary>
    [Flags]
    public enum OrphanLocations
    {
        None = 0,
        ProgramFiles = 1,
        ProgramData = 2,
        AppDataRoaming = 4,
        AppDataLocal = 8,
        AppDataLocalLow = 16,

        /// <summary>
        /// Saved Games and Documents\My Games: never preselected.
        /// </summary>
        GameSaves = 32,

        /// <summary>
        /// Steam libraries: game, workshop and shader cache folders no Steam manifest refers to.
        /// </summary>
        SteamLibraries = 64,

        All = ProgramFiles | ProgramData | AppDataRoaming | AppDataLocal | AppDataLocalLow | GameSaves | SteamLibraries,
    }
}