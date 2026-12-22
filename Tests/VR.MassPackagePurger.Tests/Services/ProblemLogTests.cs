using VR.MassPackagePurger.Common.Errors;
using VR.MassPackagePurger.Services;

namespace VR.MassPackagePurger.Tests.Services
{
    [NonParallelizable]
    public class ProblemLogTests
    {
        [Test]
        public void Reported_IsListedOnce_UntilCleared()
        {
            using var log = new ProblemLog();
            ErrorReports.Report("Steam", new IOException("broken"));
            ErrorReports.Report("Steam", new IOException("broken"));

            Assert.That(log.Problems, Is.EqualTo((string[])["Steam: broken"]));

            log.Clear();

            Assert.That(log.Problems, Is.Empty);
        }

        [Test]
        public void Disposed_ListensNoMore()
        {
            var log = new ProblemLog();
            log.Dispose();
            ErrorReports.Report("Steam", new IOException("broken"));

            Assert.That(log.Problems, Is.Empty);
        }
    }
}
