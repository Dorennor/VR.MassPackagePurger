namespace VR.MassPackagePurger.Lists.Storage
{
    /// <summary>
    /// How a condition compares, with the names used in list files.
    /// </summary>
    public enum StoredComparison
    {
        Equals,
        Any,
        Contains,
        StartsWith,
        EndsWith,
        Regex,
    }
}
