/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Management;

namespace VR.MassPackagePurger.Startup.WindowsServices
{
    /// <summary>
    /// Services through WMI (Win32_Service). Its errors come out as InvalidOperationException or UnauthorizedAccessException.
    /// </summary>
    public class ServiceManager : IServiceManager
    {
        private const string Scope = @"root\CIMV2";
        private const uint Success = 0;
        private const uint AccessDenied = 2;
        private const uint MarkedForDeletion = 16;
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(1);

        public IReadOnlyList<ServiceInfo> GetAll()
        {
            var services = new List<ServiceInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher(Scope, "SELECT Name, DisplayName, PathName, StartMode, ServiceType FROM Win32_Service");
                using var found = searcher.Get();

                foreach (var service in found)
                {
                    using (service)
                    {
                        if (service["ServiceType"] is string type && type.Contains("Process") && Read(service) is { } info)
                            services.Add(info);
                    }
                }
            }
            catch (ManagementException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            return services;
        }

        public ServiceInfo? Find(string name)
        {
            try
            {
                using var service = Open(name);
                service.Get();

                return Read(service);
            }
            catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.NotFound)
            {
                return null;
            }
            catch (ManagementException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        public void SetEnabled(string name, bool enabled)
        {
            var mode = "Disabled";

            if (enabled)
                mode = "Automatic";

            Invoke(name, "ChangeStartMode", mode);
        }

        public void Delete(string name)
        {
            Invoke(name, "Delete", null);
        }

        private static ServiceInfo? Read(ManagementBaseObject service)
        {
            if (service["Name"] is not string name || service["PathName"] is not string command)
                return null;

            return new ServiceInfo(name, service["DisplayName"] as string ?? name, command, service["StartMode"] is "Auto");
        }

        private static ManagementObject Open(string name)
        {
            var escaped = name.Replace(@"\", @"\\").Replace("\"", "\\\"");

            return new ManagementObject(Scope, $"Win32_Service.Name=\"{escaped}\"", new ObjectGetOptions { Timeout = Timeout });
        }

        private static void Invoke(string name, string method, string? startMode)
        {
            try
            {
                using var service = Open(name);
                using var parameters = service.GetMethodParameters(method);

                if (startMode is not null)
                    parameters["StartMode"] = startMode;

                using var result = service.InvokeMethod(method, parameters, new InvokeMethodOptions { Timeout = Timeout });
                CheckResult(name, method, (uint)result["ReturnValue"]);
            }
            catch (ManagementException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        private static void CheckResult(string name, string method, uint code)
        {
            switch (code)
            {
                case Success:
                case MarkedForDeletion:
                    return;

                case AccessDenied:
                    throw new UnauthorizedAccessException($"Access to the service {name} is denied.");

                default:
                    throw new InvalidOperationException($"{method} of the service {name} failed with code {code} (Win32_Service).");
            }
        }
    }
}
