using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

using Klocman.IO;
using Klocman.Tools;

using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Interfaces;

namespace VR.MassPackagePurger.Services
{
    public partial class UninstallHooks : IUninstallHooks
    {
        private const uint EsContinuous = 0x80000000;
        private const uint EsSystemRequired = 0x00000001;

        private readonly IProcessRunner processes;
        private long restorePointId = long.MinValue;

        public UninstallHooks(IProcessRunner processes)
        {
            this.processes = processes;
        }

        public Task<string?> BeginRestorePointAsync(int appCount)
        {
            return Task.Run<string?>(() =>
            {
                if (!SysRestore.SysRestoreAvailable())
                    return "System Restore is turned off";

                // -1: Windows' own rule (at most one restore point per 24 h) — the system setting is not changed.
                var description = string.Create(CultureInfo.InvariantCulture, $"Mass Package Purger: removing {appCount} apps");
                var status = SysRestore.StartRestore(description, out var id, -1);
                if (status < 0)
                    return "Windows could not create a restore point";

                this.restorePointId = id;

                return null;
            });
        }

        public void EndRestorePoint()
        {
            if (this.restorePointId == long.MinValue)
                return;

            SysRestore.EndRestore(this.restorePointId);
            this.restorePointId = long.MinValue;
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
                        var command = ProcessTools.SeparateArgsFromCommand(line);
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
            return new AwakeScope();
        }

        [LibraryImport("kernel32.dll")]
        private static partial uint SetThreadExecutionState(uint flags);

        /// <summary>
        /// The request is tied to the thread that made it, so it is made and cleared on a dedicated thread.
        /// </summary>
        private sealed class AwakeScope : IDisposable
        {
            private readonly ManualResetEventSlim release = new();

            public AwakeScope()
            {
                var thread = new Thread(() =>
                {
                    SetThreadExecutionState(EsContinuous | EsSystemRequired);
                    this.release.Wait();
                    SetThreadExecutionState(EsContinuous);
                })
                {
                    IsBackground = true,
                    Name = "Keep awake",
                };
                thread.Start();
            }

            public void Dispose()
            {
                this.release.Set();
            }
        }
    }
}