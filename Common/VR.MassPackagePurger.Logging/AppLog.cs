using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace VR.MassPackagePurger.Logging
{
    /// <summary>
    /// The log for static classes and for data objects, which get no services. Everything else has its logger injected.
    /// Writes nowhere until the program says where.
    /// </summary>
    public static class AppLog
    {
        private static volatile ILoggerFactory current = NullLoggerFactory.Instance;

        public static void Use(ILoggerFactory factory)
        {
            current = factory;
        }

        /// <summary>
        /// Before the program disposes of its services: threads that still run must not meet a disposed log.
        /// </summary>
        public static void Stop()
        {
            current = NullLoggerFactory.Instance;
        }

        public static ILogger For(Type type)
        {
            return current.CreateLogger(type);
        }
    }
}
