namespace VR.MassPackagePurger.Startup.WindowsServices
{
    /// <summary>
    /// Windows services that run a program (no drivers). Changes throw when the service is gone or access is denied.
    /// </summary>
    public interface IServiceManager
    {
        IReadOnlyList<ServiceInfo> GetAll();

        ServiceInfo? Find(string name);

        /// <summary>
        /// Start mode Automatic, or Disabled.
        /// </summary>
        void SetEnabled(string name, bool enabled);

        void Delete(string name);
    }
}
