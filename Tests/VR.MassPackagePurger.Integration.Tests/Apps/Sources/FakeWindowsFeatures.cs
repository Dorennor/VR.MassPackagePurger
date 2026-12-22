using VR.MassPackagePurger.Apps.Sources.WindowsFeatures;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    internal sealed class FakeWindowsFeatures : IWindowsFeatures
    {
        private readonly Func<IReadOnlyList<WindowsFeature>> read;

        public FakeWindowsFeatures(Func<IReadOnlyList<WindowsFeature>> read)
        {
            this.read = read;
        }

        public IReadOnlyList<WindowsFeature> Read()
        {
            return this.read();
        }
    }
}
