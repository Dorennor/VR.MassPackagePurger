using System.ComponentModel;

using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Services.Uninstall;
using VR.MassPackagePurger.Tests.Shared;

namespace VR.MassPackagePurger.Tests.Uninstall
{
    /// <summary>
    /// The user's before / after commands. Restore points are not tested here: they would be real.
    /// </summary>
    public class UninstallHooksTests
    {
        [Test]
        public async Task RunsEachLineInOrderAndWaitsForIt()
        {
            var process = FakeProcess.Exited(0);
            var runner = new FakeProcessRunner { OnStart = _ => process };

            var failed = await new UninstallHooks(runner, NullLogger<UninstallHooks>.Instance).RunCommandsAsync("C:\\Tools\\first.exe /a\r\n\r\n  C:\\Tools\\second.exe  \n");

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[@"C:\Tools\first.exe|/a", @"C:\Tools\second.exe|"]));
                Assert.That(process.WasWaitedFor, Is.True);
                Assert.That(failed, Is.Empty);
            });
        }

        [Test]
        public async Task FailedCommandIsReportedAndTheRestStillRuns()
        {
            var runner = new FakeProcessRunner();
            runner.OnStart = start =>
            {
                if (start.FileName.EndsWith("missing.exe", StringComparison.Ordinal))
                    throw new Win32Exception(2, "not found");

                return null;
            };

            var failed = await new UninstallHooks(runner, NullLogger<UninstallHooks>.Instance).RunCommandsAsync("C:\\Tools\\missing.exe\nC:\\Tools\\next.exe");

            Assert.Multiple(() =>
            {
                Assert.That(failed, Is.EqualTo((string[])[@"C:\Tools\missing.exe: not found"]));
                Assert.That(runner.Started, Has.Count.EqualTo(2));
            });
        }
    }
}
