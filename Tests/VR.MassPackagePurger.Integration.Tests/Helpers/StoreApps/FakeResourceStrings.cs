using VR.MassPackagePurger.Helpers.StoreApps;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.StoreApps
{
    /// <summary>
    /// resources.pri lookups for tests: answers from a table keyed by "pri path|resource key".
    /// </summary>
    internal sealed class FakeResourceStrings : IResourceStrings
    {
        public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<string> Lookups { get; } = [];

        public string Load(string priPath, string resourceKey)
        {
            var key = priPath + "|" + resourceKey;
            this.Lookups.Add(key);

            return this.Values.GetValueOrDefault(key, string.Empty);
        }
    }
}