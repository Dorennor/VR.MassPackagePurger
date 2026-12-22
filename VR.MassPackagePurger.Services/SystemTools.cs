using System.ComponentModel;
using System.Diagnostics;

using Klocman.IO;

using Microsoft.Win32;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Native.Machine;
using VR.MassPackagePurger.Native.Shell;

namespace VR.MassPackagePurger.Services
{
    public class SystemTools : ISystemTools
    {
        private const string RestoreKeyPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
        private const string FrequencyValue = "SystemRestorePointCreationFrequency";
        private const string TroubleshooterFile = "MicrosoftProgram_Install_and_Uninstall.meta.diagcab";
        private const string ShowHideUpdatesFile = "wushowhide.diagcab";

        private readonly IProcessRunner processes;

        public SystemTools(IProcessRunner processes)
        {
            this.processes = processes;
        }

        public bool IsRestoreAvailable => RestorePoint.IsAvailable();

        /// <summary>
        /// Windows makes at most one restore point a day unless the frequency is 0. BCU leaves it at 0 for good; here
        /// it is 0 only while the point is made, then the user's own value comes back.
        /// </summary>
        public Task<string?> CreateRestorePointAsync(string description)
        {
            return Task.Run<string?>(() =>
            {
                if (!RestorePoint.IsAvailable())
                    return "System Restore is turned off";

                var previous = ReadFrequency();

                try
                {
                    WriteFrequency(0);
                    RestorePoint.End(RestorePoint.Begin(description));

                    return null;
                }
                catch (Win32Exception ex)
                {
                    return $"Windows could not create a restore point: {ex.Message}";
                }
                finally
                {
                    WriteFrequency(previous);
                }
            });
        }

        public void StartDiskCleanup()
        {
            using var process = this.processes.Start(new ProcessStartInfo("cleanmgr.exe") { UseShellExecute = true });
        }

        /// <summary>
        /// Same file and folder as in BCU: Resources next to the app. Windows opens a .diagcab with its troubleshooting
        /// host (msdt).
        /// </summary>
        public void StartUninstallTroubleshooter()
        {
            this.StartDiagnosticPackage(TroubleshooterFile);
        }

        public void StartShowHideUpdates()
        {
            this.StartDiagnosticPackage(ShowHideUpdatesFile);
        }

        private void StartDiagnosticPackage(string fileName)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", fileName);

            if (!File.Exists(path))
                throw new FileNotFoundException("The Microsoft diagnostic package is missing next to the app", path);

            using var process = this.processes.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }

        public void InstallNetFx3()
        {
            using var process = this.processes.Start(new ProcessStartInfo(Path.Combine(WindowsFolders.SystemDirectory, "Dism.exe"), "/Online /Enable-Feature /FeatureName:NetFx3 /All")
            {
                UseShellExecute = true,
            });
        }

        public void OpenProgramsAndFeatures()
        {
            using var process = this.processes.Start(ControlPanel.CreateStartInfo(ControlPanel.ProgramsAndFeatures));
        }

        public void OpenSystemRecovery()
        {
            using var process = this.processes.Start(ControlPanel.CreateStartInfo(ControlPanel.Recovery));
        }

        private static object? ReadFrequency()
        {
            using var key = Registry.LocalMachine.OpenSubKey(RestoreKeyPath);

            return key?.GetValue(FrequencyValue);
        }

        private static void WriteFrequency(object? value)
        {
            using var key = Registry.LocalMachine.OpenSubKey(RestoreKeyPath, true);

            if (key is null)
                return;

            if (value is null)
                key.DeleteValue(FrequencyValue, false);
            else
                key.SetValue(FrequencyValue, value, RegistryValueKind.DWord);
        }
    }
}