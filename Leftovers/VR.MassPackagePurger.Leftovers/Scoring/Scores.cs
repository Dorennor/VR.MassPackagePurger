/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// What each reason is worth.
    /// </summary>
    public static class Scores
    {
        public static readonly ScoreRecord UninstallerKey = new(20, ScoreReason.UninstallerKey);
        public static readonly ScoreRecord PointsToApp = new(4, ScoreReason.PointsToApp);
        public static readonly ScoreRecord StartupMatched = new(6, ScoreReason.StartupMatched);
        public static readonly ScoreRecord ExactName = new(2, ScoreReason.ExactName);
        public static readonly ScoreRecord LooseName = new(-2, ScoreReason.LooseName);
        public static readonly ScoreRecord PublisherFolder = new(4, ScoreReason.PublisherFolder);
        public static readonly ScoreRecord AllSubfoldersMatched = new(4, ScoreReason.AllSubfoldersMatched);
        public static readonly ScoreRecord EmptyFolder = new(4, ScoreReason.EmptyFolder);
        public static readonly ScoreRecord NoSubfolders = new(2, ScoreReason.NoSubfolders);
        public static readonly ScoreRecord FilesPresent = new(0, ScoreReason.FilesPresent);
        public static readonly ScoreRecord ExecutablesPresent = new(-4, ScoreReason.ExecutablesPresent);
        public static readonly ScoreRecord ManyFiles = new(-2, ScoreReason.ManyFiles);
        public static readonly ScoreRecord InKnownFolder = new(-1, ScoreReason.InKnownFolder);
        public static readonly ScoreRecord IsPublisherName = new(-2, ScoreReason.IsPublisherName);
        public static readonly ScoreRecord GenericName = new(-3, ScoreReason.GenericName);
        public static readonly ScoreRecord SimilarApp = new(-2, ScoreReason.SimilarApp);
        public static readonly ScoreRecord NameStillUsed = new(-4, ScoreReason.NameStillUsed);
        public static readonly ScoreRecord PublisherStillUsed = new(-4, ScoreReason.PublisherStillUsed);
        public static readonly ScoreRecord FolderStillUsed = new(-7, ScoreReason.FolderStillUsed);

        public static readonly ScoreRecord NamedByApp = new(7, ScoreReason.NamedByApp);
        public static readonly ScoreRecord RecordedByInstaller = new(5, ScoreReason.RecordedByInstaller);
        public static readonly ScoreRecord NamedByPrograms = new(4, ScoreReason.NamedByPrograms);

        /// <summary>
        /// "EADesktop" of the EA app, which has an EADesktop.exe. Alone it is only a hint: the user decides.
        /// </summary>
        public static readonly ScoreRecord NamedAsProgram = new(1, ScoreReason.NamedAsProgram);

        public static readonly ScoreRecord NamedBySaveList = new(5, ScoreReason.NamedBySaveList);

        /// <summary>
        /// On top of <see cref="ExactName"/>: a name of a few letters needs a second sign.
        /// </summary>
        public static readonly ScoreRecord ShortName = new(-3, ScoreReason.ShortName);

        public static readonly ScoreRecord BelongsToOther = new(-6, ScoreReason.BelongsToOther);

        /// <summary>
        /// Another version of the app is still installed, or another app names the place too: never more than unlikely.
        /// </summary>
        public static readonly ScoreRecord SharedWithOther = new(-8, ScoreReason.SharedWithOther);

        public static readonly ScoreRecord VersionFolder = new(6, ScoreReason.VersionFolder);
        public static readonly ScoreRecord InstallFolderName = new(2, ScoreReason.InstallFolderName);

        /// <summary>
        /// "Hitman 3" for "Hitman 2": rather its sequel.
        /// </summary>
        public static readonly ScoreRecord OtherNumber = new(-3, ScoreReason.OtherNumber);

        public static readonly ScoreRecord RareWord = new(1, ScoreReason.RareWord);
        public static readonly ScoreRecord CreatedWithApp = new(1, ScoreReason.CreatedWithApp);
        public static readonly ScoreRecord CommonWords = new(-1, ScoreReason.CommonWords);

        /// <summary>
        /// Kept out of the automatic choice: it may be the uninstaller's own cleanup at the next start.
        /// </summary>
        public static readonly ScoreRecord RunOnce = new(-5, ScoreReason.RunOnce);

        public static readonly ScoreRecord StoreApp = new(-10, ScoreReason.StoreApp);

        /// <summary>
        /// The app's source named the item itself, on top of <see cref="PointsToApp"/>.
        /// </summary>
        public static readonly ScoreRecord FromSource = new(4);
    }
}