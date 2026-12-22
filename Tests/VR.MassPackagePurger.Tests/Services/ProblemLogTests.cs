using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Logging;
using VR.MassPackagePurger.Services;

namespace VR.MassPackagePurger.Tests.Services
{
    public class ProblemLogTests
    {
        [Test]
        public void SkippedPart_IsListedOnce_UntilCleared()
        {
            var log = new ProblemLog();
            using var loggers = LoggerFactory.Create(builder => builder.AddProvider(new SkippedPartProvider(log.Add)));
            var logger = loggers.CreateLogger("Test");
            logger.LogSkippedPart("Steam", new IOException("broken"));
            logger.LogSkippedPart("Steam", new IOException("broken"));

            Assert.That(log.Problems, Is.EqualTo((string[])["Steam: broken"]));

            log.Clear();

            Assert.That(log.Problems, Is.Empty);
        }

        [Test]
        public void OtherErrors_AreOnlyInTheFile()
        {
            var log = new ProblemLog();
            using var loggers = LoggerFactory.Create(builder => builder.AddProvider(new SkippedPartProvider(log.Add)));
            loggers.CreateLogger("Test").LogError(new IOException("broken"), "Uninstalling {App} failed", "One");

            Assert.That(log.Problems, Is.Empty);
        }
    }
}
