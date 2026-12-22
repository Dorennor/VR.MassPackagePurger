using System.Globalization;

using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Logging
{
    internal sealed class FileLogger : ILogger
    {
        private static readonly string Program = $"{Path.GetFileNameWithoutExtension(Environment.ProcessPath)} {Environment.ProcessId}";

        private readonly string category;
        private readonly LogFile file;
        private readonly TimeProvider timeProvider;

        public FileLogger(string category, LogFile file, TimeProvider timeProvider)
        {
            // The class is enough to find the place
            this.category = category[(category.LastIndexOf('.') + 1)..];
            this.file = file;
            this.timeProvider = timeProvider;
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel != LogLevel.None;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!this.IsEnabled(logLevel))
                return;

            var time = this.timeProvider.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
            var text = $"{time} {logLevel,-11} [{Program}] {this.category}: {formatter(state, exception)}{Environment.NewLine}";

            if (exception is not null)
                text += exception + Environment.NewLine;

            this.file.Write(text);
        }
    }
}
