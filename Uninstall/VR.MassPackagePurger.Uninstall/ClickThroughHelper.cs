/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Pipes;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Uninstall
{
    /// <summary>
    /// UninstallerAutomatizer.exe in the background; it is told the process ids through a pipe.
    /// </summary>
    public sealed class ClickThroughHelper : IClickThrough
    {
        private const string PipeName = "UninstallAutomatizerDaemon";
        private const int TimeoutMilliseconds = 7000;

        private readonly HelperPrograms helpers;
        private readonly IProcessRunner processes;
        private readonly Lock gate = new();
        private readonly ILogger<ClickThroughHelper> logger;
        private IRunningProcess? helper;
        private StreamWriter? writer;

        public ClickThroughHelper(HelperPrograms helpers, IProcessRunner processes, ILogger<ClickThroughHelper> logger)
        {
            this.logger = logger;
            this.helpers = helpers;
            this.processes = processes;
        }

        public void Start()
        {
            if (!File.Exists(this.helpers.ClickThrough))
                return;

            var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);

            try
            {
                this.helper = this.processes.Start(new ProcessStartInfo(this.helpers.ClickThrough, "/d"));
                pipe.Connect(TimeoutMilliseconds);
                this.writer = new(pipe) { AutoFlush = true };
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or Win32Exception or InvalidOperationException or UnauthorizedAccessException)
            {
                this.logger.LogWarning(ex, "Windows of quiet uninstallers are not clicked through");
                pipe.Dispose();
                this.Stop();
            }
        }

        public void Watch(IEnumerable<int> processIds)
        {
            // Several uninstallers can run at the same time.
            lock (this.gate)
            {
                foreach (var id in processIds)
                    this.Send(id.ToString(CultureInfo.InvariantCulture));
            }
        }

        public void Stop()
        {
            lock (this.gate)
            {
                this.Send("stop");
                this.CloseWriter();
            }

            try
            {
                if (this.helper is { HasExited: false } && !this.helper.WaitForExit(TimeoutMilliseconds))
                    this.helper.Kill();
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                this.logger.LogWarning(ex, "The click-through helper could not be ended");
            }

            this.helper?.Dispose();
            this.helper = null;
        }

        private void Send(string line)
        {
            try
            {
                this.writer?.WriteLine(line);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                // The user closed its window: go on without it.
                this.CloseWriter();
            }
        }

        private void CloseWriter()
        {
            try
            {
                this.writer?.Dispose();
            }
            catch (IOException ex)
            {
                this.logger.LogDebug("The click-through helper was gone: {Reason}", ex.Message);
            }

            this.writer = null;
        }
    }
}
