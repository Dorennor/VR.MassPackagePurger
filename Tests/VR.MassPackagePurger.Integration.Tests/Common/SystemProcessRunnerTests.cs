using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;

using VR.MassPackagePurger.Common.Processes;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    /// <summary>
    /// The real adapter, only with harmless Windows commands the test starts itself.
    /// </summary>
    public class SystemProcessRunnerTests
    {
        private readonly SystemProcessRunner runner = new();

        [Test]
        public void ReturnsTheExitCode()
        {
            using var process = this.runner.Start(CreateCommand("/c exit 3"));

            Assert.That(process, Is.Not.Null);
            Assert.That(process.WaitForExit(10_000), Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(process.HasExited, Is.True);
                Assert.That(process.ExitCode, Is.EqualTo(3));
            });
        }

        [Test]
        public void SeesAndKillsARunningProcessAndItsChild()
        {
            using var parent = this.runner.Start(CreateCommand("/c ping -n 30 127.0.0.1 >nul"));
            Assert.That(parent, Is.Not.Null);
            IRunningProcess? child = null;

            try
            {
                var found = SpinWait.SpinUntil(() =>
                {
                    child = parent.GetChildren().FirstOrDefault(process => process.Name.Equals("ping", StringComparison.OrdinalIgnoreCase));

                    return child is not null;
                }, TimeSpan.FromSeconds(10));

                Assert.That(found, Is.True, "child not found");
                Assert.Multiple(() =>
                {
                    Assert.That(this.runner.GetProcesses().Select(process => process.Id), Does.Contain(parent.Id));
                    Assert.That(this.runner.GetProcessesByName("ping").Select(process => process.Id), Does.Contain(child!.Id));
                    Assert.That(child.FilePath, Does.EndWith("ping.exe").IgnoreCase);
                    Assert.That(child.CommandLine, Does.Contain("127.0.0.1"));
                    Assert.That(parent.HasWindow, Is.False);
                });
            }
            finally
            {
                child?.Kill();
                parent.Kill();
            }

            Assert.That(parent.WaitForExit(10_000), Is.True);
        }

        private static ProcessStartInfo CreateCommand(string arguments)
        {
            return new ProcessStartInfo("cmd.exe", arguments) { UseShellExecute = false, CreateNoWindow = true };
        }
    }
}
