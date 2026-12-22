using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Logging
{
    public sealed class FileLoggerProvider : ILoggerProvider
    {
        public const string FileName = "MassPackagePurger.log";

        private const long LargestSize = 2 * 1024 * 1024;

        private readonly LogFile file;
        private readonly TimeProvider timeProvider;

        public FileLoggerProvider(string path, TimeProvider timeProvider, long largestSize = LargestSize)
        {
            this.file = new(path, largestSize);
            this.timeProvider = timeProvider;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new FileLogger(categoryName, this.file, this.timeProvider);
        }

        public void Dispose()
        {
            this.file.Dispose();
        }
    }
}
