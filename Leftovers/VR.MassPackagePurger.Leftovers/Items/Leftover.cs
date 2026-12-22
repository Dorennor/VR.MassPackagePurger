/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Leftovers.Scoring;

namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// Something a removed app may have left behind.
    /// </summary>
    public abstract class Leftover
    {
        protected Leftover(LeftoverApp? app, LeftoverCategory category)
        {
            this.App = app;
            this.Category = category;
        }

        /// <summary>
        /// Null for an orphan: no app is known.
        /// </summary>
        public LeftoverApp? App { get; }

        public LeftoverCategory Category { get; }

        public LeftoverScore Score { get; } = new();

        /// <summary>
        /// Holds a game's saves, or is one of them: never to be chosen automatically, however surely it is the game's.
        /// </summary>
        public bool HoldsGameSaves { get; set; }

        public abstract LeftoverKind Kind { get; }

        /// <summary>
        /// Path of the item, unique for each.
        /// </summary>
        public abstract string Location { get; }

        public override string ToString()
        {
            return $"{this.Kind}: {this.Location}";
        }
    }
}
