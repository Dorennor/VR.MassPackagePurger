using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Logging
{
    public static class AppLogging
    {
        /// <summary>
        /// Everything goes to the log file; needs a <see cref="TimeProvider"/>.
        /// </summary>
        /// <param name="directory">The Logs folder.</param>
        public static IServiceCollection AddAppLogging(this IServiceCollection services, string directory)
        {
            services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Debug));

            return services.AddSingleton<ILoggerProvider>(provider =>
                new FileLoggerProvider(Path.Combine(directory, FileLoggerProvider.FileName), provider.GetRequiredService<TimeProvider>()));
        }

        /// <summary>
        /// For the helper programs, which have no services: they write to the log of the app they lie beside.
        /// </summary>
        public static void StartForHelper()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Logs", FileLoggerProvider.FileName);

            AppLog.Use(LoggerFactory.Create(builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(new FileLoggerProvider(path, TimeProvider.System))));
        }
    }
}
