using System.Diagnostics;
using System.Text;

using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Common.Processes
{
    public sealed class SystemProcessOutput : IProcessOutput
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

        private readonly ILogger<SystemProcessOutput> logger;

        public SystemProcessOutput(ILogger<SystemProcessOutput> logger)
        {
            this.logger = logger;
        }

        public string Read(string fileName, string arguments)
        {
            var stopwatch = Stopwatch.StartNew();
            using var process = Process.Start(new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
            }) ?? throw new InvalidOperationException($"{fileName} did not start.");

            var output = process.StandardOutput.ReadToEndAsync();

            if (!output.Wait(Timeout))
            {
                process.Kill(true);

                throw new TimeoutException($"{fileName} {arguments} did not finish in {Timeout.TotalMinutes} minutes.");
            }

            this.logger.LogDebug("[Timing] {Program} {Arguments} took {Milliseconds} ms", fileName, arguments, stopwatch.ElapsedMilliseconds);

            return output.Result;
        }
    }
}
