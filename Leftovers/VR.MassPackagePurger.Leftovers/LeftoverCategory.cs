namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// Where a leftover was found. The orphan locations carry the names of <see cref="OrphanLocations"/>.
    /// </summary>
    public enum LeftoverCategory
    {
        Files,
        UninstallerFolder,
        SteamCache,
        ErrorReports,
        Prefetch,
        Shortcut,
        Startup,
        CleanupCommand,
        Registry,
        UninstallerKey,
        InstallerFolders,
        RegisteredApps,
        Com,
        EventLog,
        Tracing,
        HeapLeaks,
        Firewall,
        Compatibility,
        UserAssist,
        AudioPolicy,
        ProgramFiles,
        ProgramData,
        AppDataRoaming,
        AppDataLocal,
        AppDataLocalLow,
        GameSaves,
        SteamLibraries,
    }
}
