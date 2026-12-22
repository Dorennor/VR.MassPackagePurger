using System.Diagnostics;

namespace VR.MassPackagePurger.Apps.Scanning
{
    /// <summary>
    /// Counts the steps of a scan, writes down how long they took and ends it when it is cancelled.
    /// </summary>
    internal sealed class ScanProgress
    {
        private const int StepCount = 8;

        private readonly IProgress<AppScanProgress>? target;
        private readonly CancellationToken cancellationToken;
        private readonly Stopwatch watch = Stopwatch.StartNew();

        private AppScanProgress current = new(string.Empty, null, 0, StepCount);

        public ScanProgress(IProgress<AppScanProgress>? target, CancellationToken cancellationToken)
        {
            this.target = target;
            this.cancellationToken = cancellationToken;
        }

        public void StartStep(string name)
        {
            Trace.WriteLine($"[Timing] {this.watch.ElapsedMilliseconds} ms: {name}");
            this.current = new(name, null, this.current.Current + 1, StepCount);
            this.Report(null);
        }

        /// <summary>
        /// What the step is busy with; from any thread.
        /// </summary>
        public void Report(string? detail)
        {
            this.cancellationToken.ThrowIfCancellationRequested();
            this.target?.Report(this.current with { Detail = detail });
        }
    }
}
