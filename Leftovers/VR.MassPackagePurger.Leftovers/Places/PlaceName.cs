namespace VR.MassPackagePurger.Leftovers.Places
{
    internal static class PlaceName
    {
        /// <summary>
        /// Can be a single folder or key: no path, nothing Windows would change.
        /// </summary>
        public static bool IsUsable(string? name)
        {
            return !string.IsNullOrWhiteSpace(name)
                && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                && name.Trim(' ', '.') == name;
        }
    }
}
