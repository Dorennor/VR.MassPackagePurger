using VR.MassPackagePurger.Helpers.StoreApps;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.StoreApps
{
    /// <summary>
    /// Package catalog for tests: a fixed package list and a scripted removal result. Never touches Windows' packages.
    /// </summary>
    internal sealed class FakePackageCatalog : IPackageCatalog
    {
        public List<StorePackage> Packages { get; } = [];

        public List<string> Removed { get; } = [];

        public PackageRemoval Removal { get; set; } = new(PackageRemovalStatus.Completed, "Completed", string.Empty, string.Empty);

        public IReadOnlyList<StorePackage> FindPackages(Action<Exception> onError)
        {
            return this.Packages;
        }

        public PackageRemoval RemovePackage(string fullName)
        {
            this.Removed.Add(fullName);

            return this.Removal;
        }
    }
}