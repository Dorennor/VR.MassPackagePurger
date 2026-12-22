/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Startup.WindowsServices
{
    /// <summary>
    /// Services of programs; those that run from the Windows folder belong to Windows and are left out.
    /// </summary>
    public class ServiceEntrySource : IStartupSource
    {
        private readonly IServiceManager services;

        public ServiceEntrySource(IServiceManager services)
        {
            this.services = services;
        }

        public StartupKind Kind => StartupKind.Service;

        public IReadOnlyList<StartupEntry> Read()
        {
            return [.. this.services.GetAll()
                .Where(service => !service.Command.Contains(WindowsFolders.WindowsDirectory, StringComparison.OrdinalIgnoreCase))
                .Select(service => new ServiceEntry(this.services, service))];
        }
    }
}
