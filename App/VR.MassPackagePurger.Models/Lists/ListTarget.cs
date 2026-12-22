namespace VR.MassPackagePurger.Models.Lists
{
    /// <summary>
    /// A property a condition can test: BCU id, localised name and, for yes/no and enum properties, the possible values.
    /// </summary>
    public record ListTarget(string Id, string Name, IReadOnlyList<string> Choices);
}