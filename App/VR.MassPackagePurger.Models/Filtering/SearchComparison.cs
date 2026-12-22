namespace VR.MassPackagePurger.Models.Filtering
{
    /// <summary>
    /// How the search text is compared (BCU search options).
    /// </summary>
    public enum SearchComparison
    {
        Contains,
        AnyWord,
        Equals,
        StartsWith,
        EndsWith,
        Regex,
    }
}