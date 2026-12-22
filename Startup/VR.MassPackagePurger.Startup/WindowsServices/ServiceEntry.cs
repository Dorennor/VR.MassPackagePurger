/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.RegistryKeys;

namespace VR.MassPackagePurger.Startup.WindowsServices
{
    /// <summary>
    /// A service; enabled means it starts with Windows, so one started on demand counts as off.
    /// </summary>
    public class ServiceEntry : StartupEntry
    {
        private const string ServicesKey = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services";

        private readonly IServiceManager services;

        public ServiceEntry(IServiceManager services, ServiceInfo service)
            : base(service.Name, service.DisplayName, string.Empty, ServicesKey)
        {
            this.services = services;
            this.IsEnabled = service.StartsAutomatically;
            this.Command = service.Command;
            this.CommandFilePath = FindCommandFile(service.Command);
            this.ReadProgramFile();
        }

        public override StartupKind Kind => StartupKind.Service;

        public override string FullPath => ServicesKey + '\\' + this.Name;

        public override void Refresh()
        {
            this.IsEnabled = this.services.Find(this.Name) is { StartsAutomatically: true };
        }

        public override void SetEnabled(bool enabled)
        {
            this.services.SetEnabled(this.Name, enabled);
            this.IsEnabled = enabled;
        }

        public override void Delete()
        {
            // A running service disappears only after it stops; disabled, it at least won't start again
            try
            {
                this.SetEnabled(false);
            }
            catch (InvalidOperationException)
            {
                // Deleting is what counts
            }

            this.services.Delete(this.Name);
        }

        public override bool Exists()
        {
            try
            {
                return this.services.Find(this.Name) is not null;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        public override void Backup(string folder)
        {
            if (!RegistryFile.Export(GetBackupPath(folder, "Service", this.EntryName, ".reg"), [this.FullPath]))
                throw new IOException($"The service could not be saved: {this.FullPath}");
        }
    }
}
