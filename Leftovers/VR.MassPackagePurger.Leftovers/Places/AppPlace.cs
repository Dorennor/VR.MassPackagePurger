namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// A folder, file or registry key the app or its installer names itself, whether it exists or not.
    /// </summary>
    /// <param name="Path">Full path; a key starts with its root ("HKEY_CURRENT_USER").</param>
    /// <param name="MayHoldSaves">Games keep their saves there.</param>
    public sealed record AppPlace(string Path, PlaceSource Source, bool MayHoldSaves = false)
    {
        public bool IsKey => this.Path.StartsWith("HKEY_", StringComparison.OrdinalIgnoreCase);
    }
}
