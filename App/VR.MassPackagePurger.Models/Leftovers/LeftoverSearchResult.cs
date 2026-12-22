namespace VR.MassPackagePurger.Models.Leftovers
{
    /// <param name="Items">Leftovers that may be removed.</param>
    /// <param name="ProtectedSkipped">Items the search found but that lie in protected folders; they are never offered.</param>
    public record LeftoverSearchResult(IReadOnlyList<LeftoverItem> Items, IReadOnlyList<string> ProtectedSkipped);
}