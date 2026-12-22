/*
    Copyright (c) 2018 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): BCU's OculusHelper registry lookup
    (FindOculusLibraryLocations), KlocTools' WMI volume lookup (PathTools.PopulateVolumeIdLookup), CloseOculusClient and
    RestartOculusService as the IOculusEnvironment adapter; messages to a TextWriter.
*/

using System.Diagnostics;
using System.Management;
using System.ServiceProcess;

using Microsoft.Win32;

namespace VR.MassPackagePurger.Helpers.Oculus
{
    /// <summary>
    /// The real Oculus environment: registry, WMI, the OculusClient process and the OVRService service.
    /// </summary>
    public sealed class OculusEnvironment : IOculusEnvironment
    {
        private const string UserLibrariesKey = @"Software\Oculus VR, LLC\Oculus\Libraries";

        private static readonly string[] SoftwareKeys = [@"SOFTWARE\Oculus VR, LLC\Oculus", @"SOFTWARE\WOW6432Node\Oculus VR, LLC\Oculus"];

        private static readonly TimeSpan ServiceTimeout = TimeSpan.FromSeconds(20);

        private readonly TextWriter output;

        /// <summary>
        /// The environment, reporting to <paramref name="output"/>.
        /// </summary>
        public OculusEnvironment(TextWriter output)
        {
            ArgumentNullException.ThrowIfNull(output);

            this.output = output;
        }

        /// <inheritdoc />
        public IReadOnlyList<string> FindLibraryPaths()
        {
            var paths = new List<string>();

            // The default library is in the install folder and is not listed under Libraries.
            foreach (var softwareKey in SoftwareKeys)
            {
                try
                {
                    using var key = Registry.LocalMachine.OpenSubKey(softwareKey);

                    if (key?.GetValue("Base", null, RegistryValueOptions.None) is string path)
                        paths.Add(path);
                }
                catch (SystemException exception)
                {
                    this.output.WriteLine(exception);
                }
            }

            // Each user can have their own libraries.
            foreach (var userName in Registry.Users.GetSubKeyNames())
            {
                try
                {
                    using var key = Registry.Users.OpenSubKey(Path.Combine(userName, UserLibrariesKey), false);

                    if (key is null)
                        continue;

                    foreach (var libraryKeyName in key.GetSubKeyNames())
                    {
                        using var libraryKey = key.OpenSubKey(libraryKeyName);

                        if (libraryKey?.GetValue("Path", null, RegistryValueOptions.None) is string path)
                            paths.Add(path);
                    }
                }
                catch (SystemException exception)
                {
                    this.output.WriteLine(exception);
                }
            }

            return paths;
        }

        /// <inheritdoc />
        public IReadOnlyDictionary<string, string> GetVolumeDriveLetters()
        {
            var lookup = new Dictionary<string, string>();

            try
            {
                using var searcher = new ManagementObjectSearcher("root\\CIMV2", "SELECT * FROM Win32_Volume");

                foreach (var volume in searcher.Get().OfType<ManagementObject>())
                {
                    var id = (volume["DeviceID"] as string)?.TrimEnd('\\', '/');
                    var driveLetter = volume["DriveLetter"] as string;

                    if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(driveLetter))
                        lookup.Add(id, driveLetter);
                }
            }
            catch (ManagementException exception)
            {
                this.output.WriteLine($"An error occurred while querying for WMI data: {exception.Message}");
            }

            return lookup;
        }

        /// <inheritdoc />
        public void CloseClient()
        {
            var processes = Process.GetProcessesByName("OculusClient");

            if (processes.Length == 0)
                return;

            this.output.WriteLine("Closing Oculus Client...");

            foreach (var process in processes)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(true);
                }
                catch (SystemException exception)
                {
                    this.output.WriteLine($"Failed to kill process {process.ProcessName} - {exception.Message}");
                    this.output.WriteLine("Please close the Oculus Client manually to continue.");
                }
            }

            this.output.WriteLine("Waiting for Oculus Client to close...");

            while (processes.Any(process => !process.HasExited))
                Thread.Sleep(250);
        }

        /// <inheritdoc />
        public void RestartService()
        {
            try
            {
                // The library service can't restart itself: it goes through OVRService.
                using var service = new ServiceController("OVRService");

                if (service.Status == ServiceControllerStatus.Stopped)
                    return;

                if (service.Status == ServiceControllerStatus.Running || service.Status == ServiceControllerStatus.StartPending)
                {
                    this.output.WriteLine("Stopping Oculus VR Services...");
                    service.Stop();
                }

                service.WaitForStatus(ServiceControllerStatus.Stopped, ServiceTimeout);
                this.output.WriteLine("Restarting Oculus VR Services...");
                service.Start();
                service.WaitForStatus(ServiceControllerStatus.Running, ServiceTimeout);
            }
            catch (SystemException exception)
            {
                this.output.WriteLine("Restarting Oculus VR Service failed - " + exception.Message);
            }
        }
    }
}