using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Integration.Tests.Uninstall
{
    internal sealed class FakeClickThrough : IClickThrough
    {
        public List<int> Watched { get; } = [];

        public void Start()
        {
        }

        public void Watch(IEnumerable<int> processIds)
        {
            this.Watched.AddRange(processIds);
        }

        public void Stop()
        {
        }
    }
}
