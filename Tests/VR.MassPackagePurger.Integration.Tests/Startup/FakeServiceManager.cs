using VR.MassPackagePurger.Startup.WindowsServices;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    internal sealed class FakeServiceManager : IServiceManager
    {
        public List<ServiceInfo> Services { get; } = [];

        /// <summary>
        /// SetEnabled fails, as for a service with a damaged configuration.
        /// </summary>
        public bool FailsToSwitch { get; set; }

        public IReadOnlyList<ServiceInfo> GetAll()
        {
            return [.. this.Services];
        }

        public ServiceInfo? Find(string name)
        {
            return this.Services.Find(service => service.Name == name);
        }

        public void SetEnabled(string name, bool enabled)
        {
            if (this.FailsToSwitch)
                throw new InvalidOperationException(name);

            var index = this.Services.FindIndex(service => service.Name == name);
            this.Services[index] = this.Services[index] with { StartsAutomatically = enabled };
        }

        public void Delete(string name)
        {
            this.Services.RemoveAll(service => service.Name == name);
        }
    }
}
