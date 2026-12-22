using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Native.Machine;

namespace VR.MassPackagePurger.Services.Uninstall
{
    public class UninstallHooks : IUninstallHooks
    {
        private readonly IProcessRunner processes;
        private readonly ILogger<UninstallHooks> logger;
        private long restorePointId = long.MinValue;

        public UninstallHooks(IProcessRunner processes, ILogger<UninstallHooks> logger)
        {
            this.logger = logger;
            this.processes = processes;
        }

        public Task<string?> BeginRestorePointAsync(int appCount)
        {
            return Task.Run<string?>(() =>
            {
                if (!RestorePoint.IsAvailable())
                    return "System Restore is turned off";

                // Windows' own rule (at most one restore point per 24 h) — the system setting is not changed.
                var description = string.Create(CultureInfo.InvariantCulture, $"Mass Package Purger: removing {appCount} apps");

                try
                {
                    this.restorePointId = RestorePoint.Begin(description);

                    return null;
                }
                catch (Win32Exception ex)
                {
                    return $"Windows could not create a restore point: {ex.Message}";
                }
            });
        }

        public void EndRestorePoint()
        {
            if (this.restorePointId == long.MinValue)
                return;

            var id = this.restorePointId;
            this.restorePointId = long.MinValue;

            try
            {
                RestorePoint.End(id);
            }
            catch (Win32Exception ex)
            {
                this.logger.LogWarning(ex, "Finishing the restore point failed");
            }
        }

        public Task<IReadOnlyList<string>> RunCommandsAsync(string commands)
        {
            return Task.Run<IReadOnlyList<string>>(() =>
            {
                var failed = new List<string>();
                var lines = commands.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                foreach (var line in lines)
                {
                    try
                    {
                        var command = ProgramCommand.Parse(line);
                        using var process = this.processes.Start(new ProcessStartInfo(command.FileName, command.Arguments ?? string.Empty)
                        {
                            UseShellExecute = true,
                        });
                        process?.WaitForExit();
                    }
                    catch (Exception ex) when (ex is Win32Exception or ArgumentException or InvalidOperationException or IOException)
                    {
                        failed.Add($"{line}: {ex.Message}");
                    }
                }

                return failed;
            });
        }

        public IDisposable KeepAwake()
        {
            return new KeepAwakeScope();
        }
    }
}
