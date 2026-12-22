using VR.MassPackagePurger.Leftovers;

namespace VR.MassPackagePurger.Models.Leftovers
{
    /// <summary>
    /// One leftover as the UI sees it, with its texts.
    /// </summary>
    public class LeftoverItem
    {
        public LeftoverItem(Leftover leftover)
        {
            this.Leftover = leftover;
        }

        public Leftover Leftover { get; }

        public required string AppName { get; init; }

        /// <summary>
        /// Path of the folder, file or registry key (or a description for startup entries and commands).
        /// </summary>
        public string Location => this.Leftover.Location;

        public required string Category { get; init; }

        public LeftoverKind Kind => this.Leftover.Kind;

        public LeftoverConfidence Confidence => this.Leftover.Score.Confidence;

        /// <summary>
        /// Shown in a group of its own and never checked automatically.
        /// </summary>
        public bool IsGameSave => this.Leftover.HoldsGameSaves;

        public int Score => this.Leftover.Score.Total;

        /// <summary>
        /// Of a file or folder; 0 for anything else.
        /// </summary>
        public long Size { get; init; }

        /// <summary>
        /// The Recycle Bin can't take it.
        /// </summary>
        public bool IsPermanent { get; init; }

        /// <summary>
        /// Why the search thinks this belongs to the app (one reason per line, with its score).
        /// </summary>
        public required string Reasons { get; init; }
    }
}