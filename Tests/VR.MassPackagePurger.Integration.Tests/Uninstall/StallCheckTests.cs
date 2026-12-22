using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Tests.Shared;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Integration.Tests.Uninstall
{
    public class StallCheckTests
    {
        private const int EnoughRounds = 31;

        [Test]
        public void IdleForHalfAMinute_IsStuck()
        {
            var results = Check(new FakeProcess { Usage = () => new ProcessUsage(TimeSpan.FromSeconds(1), 100) });

            Assert.Multiple(() =>
            {
                Assert.That(results.Take(EnoughRounds - 1), Has.None.True);
                Assert.That(results[^1], Is.True);
            });
        }

        [Test]
        public void OneWorkingProcess_IsEnough()
        {
            var bytes = 0L;
            var idle = new FakeProcess { Usage = () => new ProcessUsage(TimeSpan.Zero, 0) };
            var busy = new FakeProcess { Usage = () => new ProcessUsage(TimeSpan.Zero, bytes += 10_000_000) };

            Assert.That(Check(idle, busy), Has.None.True);
        }

        [Test]
        public void NothingMeasured_SaysNothing()
        {
            Assert.That(Check(new FakeProcess()), Has.None.True);
        }

        private static List<bool> Check(params IRunningProcess[] processes)
        {
            var check = new StallCheck(TimeProvider.System, TimeSpan.FromMilliseconds(1));

            return [.. Enumerable.Range(0, EnoughRounds).Select(_ => check.IsStuck(processes))];
        }
    }
}
