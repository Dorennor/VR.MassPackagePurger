using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Logging
{
    internal sealed class SkippedPartLogger : ILogger
    {
        private readonly Action<string, Exception> report;

        public SkippedPartLogger(Action<string, Exception> report)
        {
            this.report = report;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel == LogLevel.Error;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (eventId != SkippedPartExtensions.SkippedPart || exception is null || state is not IEnumerable<KeyValuePair<string, object?>> values)
                return;

            var part = values.First(value => value.Key == SkippedPartExtensions.PartName).Value;
            this.report(part?.ToString() ?? string.Empty, exception);
        }
    }
}
