namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// What speaks for or against an item belonging to the app.
    /// </summary>
    public enum ScoreReason
    {
        UninstallerKey,
        PointsToApp,
        StartupMatched,
        ExactName,
        LooseName,
        PublisherFolder,
        AllSubfoldersMatched,
        EmptyFolder,
        NoSubfolders,
        FilesPresent,
        ExecutablesPresent,
        ManyFiles,
        InKnownFolder,
        IsPublisherName,
        GenericName,
        SimilarApp,
        NameStillUsed,
        PublisherStillUsed,
        FolderStillUsed,
        RunOnce,
        StoreApp,
        NoInstalledApp,
        ChangedRecently,
        GameSaves,
        NoSteamManifest,
        NamedByApp,
        RecordedByInstaller,
        NamedByPrograms,
        NamedBySaveList,
        ShortName,
        BelongsToOther,
        SharedWithOther,
        VersionFolder,
        InstallFolderName,
        OtherNumber,
        RareWord,
        CommonWords,
        CreatedWithApp,
        NamedAsProgram,
    }
}