using Microsoft.Extensions.Logging;

namespace VR.MassPackagePurger.Logging
{
    public static class SkippedPartExtensions
    {
        internal const string PartName = "Part";

        internal static readonly EventId SkippedPart = new(1, nameof(SkippedPart));

        /// <summary>
        /// A part of a scan or a search failed and the rest went on. The user is told too: the result is not complete.
        /// </summary>
        /// <param name="part">What the user knows it as: an app source, a place.</param>
        public static void LogSkippedPart(this ILogger logger, string part, Exception exception)
        {
            logger.LogError(SkippedPart, exception, "Skipped: {Part}", part);
        }
    }
}
