using System.Diagnostics;
using System.Text;

namespace VR.MassPackagePurger.Common.Processes
{
    public sealed class SystemProcessOutput : IProcessOutput
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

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

            Trace.WriteLine($"[Performance] Running command {fileName} {arguments} took {stopwatch.ElapsedMilliseconds}ms");

            return output.Result;
        }
    }
}
