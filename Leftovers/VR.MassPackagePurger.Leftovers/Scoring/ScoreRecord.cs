/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

namespace VR.MassPackagePurger.Leftovers.Scoring
{
    /// <param name="Reason">Null when there is nothing to explain (depth of the folder).</param>
    public sealed record ScoreRecord(int Change, ScoreReason? Reason = null);
}
