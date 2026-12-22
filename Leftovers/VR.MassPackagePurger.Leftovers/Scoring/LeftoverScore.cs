/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <summary>
    /// The sum of all that speaks for and against an item; each reason counts once.
    /// </summary>
    public sealed class LeftoverScore
    {
        private const int Questionable = 0;
        private const int Good = 2;
        private const int VeryGood = 5;

        private readonly List<ScoreRecord> records = [];

        public IReadOnlyList<ScoreRecord> Records => this.records;

        public int Total => this.records.Sum(record => record.Change);

        public LeftoverConfidence Confidence
        {
            get
            {
                // However much else fits: another installed app says it is its own too
                if (this.records.Count == 0 || this.records.Any(record => record.Reason == ScoreReason.SharedWithOther))
                    return LeftoverConfidence.Bad;

                switch (this.Total)
                {
                    case >= VeryGood:
                        return LeftoverConfidence.VeryGood;

                    case >= Good:
                        return LeftoverConfidence.Good;

                    case >= Questionable:
                        return LeftoverConfidence.Questionable;

                    default:
                        return LeftoverConfidence.Bad;
                }
            }
        }

        public void Add(params IEnumerable<ScoreRecord> added)
        {
            foreach (var record in added)
            {
                if (!this.records.Contains(record))
                    this.records.Add(record);
            }
        }
    }
}
