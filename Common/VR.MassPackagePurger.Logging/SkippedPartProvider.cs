using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Logging
{
    /// <summary>
    /// Passes on what was logged with <see cref="SkippedPartExtensions.LogSkippedPart"/>, from any thread.
    /// </summary>
    public sealed class SkippedPartProvider : ILoggerProvider
    {
        private readonly Action<string, Exception> report;

        public SkippedPartProvider(Action<string, Exception> report)
        {
            this.report = report;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new SkippedPartLogger(this.report);
        }

        public void Dispose()
        {
        }
    }
}
