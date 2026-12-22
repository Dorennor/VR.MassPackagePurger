using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Scanning
{
    internal sealed class FakeAppSource : IAppSource
    {
        private readonly Func<IReadOnlyList<AppEntry>> read;

        public FakeAppSource(AppSourceKind kind, Func<IReadOnlyList<AppEntry>> read)
        {
            this.Kind = kind;
            this.read = read;
        }

        public AppSourceKind Kind { get; }

        public IReadOnlyList<AppEntry> Read()
        {
            return this.read();
        }
    }
}
