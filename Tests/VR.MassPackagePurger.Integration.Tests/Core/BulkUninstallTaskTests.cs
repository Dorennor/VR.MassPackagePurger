using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

using UninstallTools;
using UninstallTools.Uninstaller;

using VR.MassPackagePurger.Tests.Shared;

namespace VR.MassPackagePurger.Integration.Tests.Core
{
    /// <summary>
    /// BCU's whole uninstall task on fake processes: what starts, how exit codes are read, waiting, retry, stopping.
    /// </summary>
    [Parallelizable(ParallelScope.Children)]
    public class BulkUninstallTaskTests
    {
        private const string QuietCommand = @"C:\Apps\unins000.exe|/VERYSILENT";
        private const string LoudCommand = @"C:\Apps\unins000.exe|";

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        [Test]
        public void QuietRunStartsTheQuietCommandOnceWithLowPriority()
        {
            var runner = new FakeProcessRunner();
            var process = FakeProcess.Exited(0);
            runner.OnStart = _ => process;
            var entry = CreateEntry("App");

            Run(runner, Quiet(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[QuietCommand]));
                Assert.That(process.HasLowPriority, Is.True);
                Assert.That(entry.CurrentStatus, Is.EqualTo(UninstallStatus.Completed));
                Assert.That(entry.Finished, Is.True);
            });
        }

        [Test]
        public void LoudRunStartsTheNormalCommand()
        {
            var runner = new FakeProcessRunner();
            var process = FakeProcess.Exited(0);
            runner.OnStart = _ => process;

            Run(runner, Loud(), CreateEntry("App"));

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[LoudCommand]));
                Assert.That(process.HasLowPriority, Is.False);
            });
        }

        [Test]
        public void SimulationStartsNothing()
        {
            var runner = new FakeProcessRunner();
            var entry = CreateEntry("App");

            Run(runner, new BulkUninstallConfiguration(false, true, true, false, false), entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.Empty);
                Assert.That(entry.CurrentStatus, Is.EqualTo(UninstallStatus.Completed));
            });
        }

        [TestCase(UninstallStatus.Protected)]
        [TestCase(UninstallStatus.Invalid)]
        public void EntriesThatDoNotWaitAreNeverStarted(UninstallStatus status)
        {
            var runner = new FakeProcessRunner();
            var skipped = CreateEntry("Protected", status: status);
            var normal = CreateEntry("Normal", command: @"C:\Other\unins000.exe");

            Run(runner, Loud(), skipped, normal);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[@"C:\Other\unins000.exe|"]));
                Assert.That(skipped.CurrentStatus, Is.EqualTo(status));
            });
        }

        // 1602: cancelled in the MSI dialog; NSIS and simple delete return 1 / 2 on cancel; 1627 is fine for NSIS.
        [TestCase(UninstallerType.InnoSetup, 0, UninstallStatus.Completed)]
        [TestCase(UninstallerType.InnoSetup, 1, UninstallStatus.Failed)]
        [TestCase(UninstallerType.InnoSetup, 5, UninstallStatus.Failed)]
        [TestCase(UninstallerType.InnoSetup, 1602, UninstallStatus.Failed)]
        [TestCase(UninstallerType.InnoSetup, -1073741510, UninstallStatus.Skipped)]
        [TestCase(UninstallerType.Msiexec, 1602, UninstallStatus.Skipped)]
        [TestCase(UninstallerType.Msiexec, 1603, UninstallStatus.Failed)]
        [TestCase(UninstallerType.Nsis, 1, UninstallStatus.Skipped)]
        [TestCase(UninstallerType.Nsis, 2, UninstallStatus.Skipped)]
        [TestCase(UninstallerType.Nsis, 1627, UninstallStatus.Completed)]
        [TestCase(UninstallerType.SimpleDelete, 1, UninstallStatus.Skipped)]
        public void ExitCodeDecidesTheStatus(UninstallerType kind, int exitCode, UninstallStatus expected)
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(exitCode) };
            var entry = CreateEntry("App", kind);

            Run(runner, Loud(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(entry.CurrentStatus, Is.EqualTo(expected));
                Assert.That(entry.CurrentError is null, Is.EqualTo(expected == UninstallStatus.Completed));
                Assert.That(runner.Started, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void FailedQuietRunIsRetriedOnce()
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(77) };
            var entry = CreateEntry("App");

            Run(runner, Quiet(retry: true), entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[QuietCommand, QuietCommand]));
                Assert.That(entry.CurrentStatus, Is.EqualTo(UninstallStatus.Failed));
            });
        }

        /// <summary>
        /// Pinned as BCU has it, probably a mistake there: "safe mode" (run the original command) is meant for the retry,
        /// but the first try gets it, and the retry runs from the temp copy.
        /// </summary>
        [Test]
        public void LoudNsisRunsTheOriginalFirstAndTheTempCopyOnRetry()
        {
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "MppBulk_" + Guid.NewGuid().ToString("N"))).FullName;
            var uninstaller = Path.Combine(folder, "uninst.exe");
            var name = Guid.NewGuid().ToString("N")[..8];
            var copy = Path.Combine(Path.GetTempPath(), name + "_uninst.exe");
            File.WriteAllText(uninstaller, "MZ Nullsoft fake");

            try
            {
                var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(77) };

                Run(runner, Loud(), CreateEntry(name, UninstallerType.Nsis, uninstaller));

                Assert.That(runner.Commands, Is.EqualTo((string[])[uninstaller + "|", copy + "|_?=" + folder]));
            }
            finally
            {
                File.Delete(copy);
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void ProcessThatCannotStartFailsTheEntry()
        {
            var runner = new FakeProcessRunner { OnStart = _ => throw new System.ComponentModel.Win32Exception(2) };
            var entry = CreateEntry("App");

            Run(runner, Loud(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(entry.CurrentStatus, Is.EqualTo(UninstallStatus.Failed));
                Assert.That(entry.CurrentError, Is.TypeOf<FormatException>());
            });
        }

        [Test]
        public void WaitsForChildrenAfterTheUninstallerEnds()
        {
            var child = new FakeProcess("child");
            var parent = new FakeProcess { Children = [child] };
            parent.Exit(0);
            var runner = new FakeProcessRunner { OnStart = _ => parent };

            AssertWaitsFor(child, runner, CreateEntry("App"));
        }

        [Test]
        public void WaitsForNewProcessesFromTheInstallFolder()
        {
            var runner = new FakeProcessRunner();
            var before = new FakeProcess("before") { FilePath = @"C:\Apps\App\tray.exe" };
            var spawned = new FakeProcess("spawned") { FilePath = @"C:\Apps\App\cleanup.exe" };
            runner.AddRunning(before);
            runner.OnStart = _ =>
            {
                runner.AddRunning(spawned);

                return FakeProcess.Exited(0);
            };
            var entry = CreateEntry("App");
            entry.UninstallerEntry.InstallLocation = @"C:\Apps\App";

            AssertWaitsFor(spawned, runner, entry);
            Assert.That(before.HasExited, Is.False, "a process from before the uninstall is not waited for or touched");
        }

        [Test]
        public void TerminateKillsTheUninstallerAndItsChildren()
        {
            var child = new FakeProcess("child");
            var parent = new FakeProcess { Children = [child] };
            var unrelated = new FakeProcess("unrelated");
            var runner = new FakeProcessRunner { OnStart = _ => parent };
            runner.AddRunning(unrelated);
            var entry = CreateEntry("App");
            using var task = CreateTask(runner, Loud(), entry);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            entry.SkipWaiting(true);
            WaitUntil(() => task.Finished);

            Assert.Multiple(() =>
            {
                Assert.That(parent.WasKilled, Is.True);
                Assert.That(child.WasKilled, Is.True);
                Assert.That(unrelated.WasKilled, Is.False);
                Assert.That(entry.CurrentStatus, Is.EqualTo(UninstallStatus.Skipped));
            });
        }

        [Test]
        public void AbortSkipsTheWaitingOnesAndKillsNothing()
        {
            var process = new FakeProcess();
            var runner = new FakeProcessRunner { OnStart = _ => process };
            var first = CreateEntry("First");
            var second = CreateEntry("Second");
            using var task = CreateTask(runner, Loud(), first, second);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            task.Aborted = true;
            WaitUntil(() => task.Finished);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Started, Has.Count.EqualTo(1));
                Assert.That(process.WasKilled, Is.False);
                Assert.That(second.CurrentStatus, Is.EqualTo(UninstallStatus.Skipped));
            });
        }

        // Publisher, own window: two run side by side only with different publishers and at most one window.
        [TestCase("One", "Two", true, 2)]
        [TestCase("Same", "Same", true, 1)]
        [TestCase("One", "Two", false, 1)]
        public void RunsSideBySideOnlyWithoutCollisions(string firstPublisher, string secondPublisher, bool quiet, int expectedAtOnce)
        {
            var processes = new List<FakeProcess>();
            var runner = new FakeProcessRunner();
            runner.OnStart = _ =>
            {
                var process = new FakeProcess();

                lock (processes)
                    processes.Add(process);

                return process;
            };
            var first = CreateEntry("First", UninstallerType.InnoSetup, publisher: firstPublisher, quiet: quiet);
            var second = CreateEntry("Second", UninstallerType.Nsis, publisher: secondPublisher, quiet: quiet);
            using var task = CreateTask(runner, Quiet(), first, second);
            task.ConcurrentUninstallerCount = 2;

            task.Start();
            WaitUntil(() => runner.Started.Count == expectedAtOnce);
            // Several rounds of the task's 500 ms loop: enough to start the other one if it were allowed.
            Thread.Sleep(1600);
            var atOnce = runner.Started.Count;

            WaitUntil(() =>
            {
                lock (processes)
                    processes.ForEach(process => process.Exit(0));

                return task.Finished;
            });

            Assert.Multiple(() =>
            {
                Assert.That(atOnce, Is.EqualTo(expectedAtOnce));
                Assert.That(runner.Started, Has.Count.EqualTo(2));
            });
        }

        private static void AssertWaitsFor(FakeProcess process, FakeProcessRunner runner, BulkUninstallEntry entry)
        {
            using var task = CreateTask(runner, Loud(), entry);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            Thread.Sleep(1500);
            var statusWhileRunning = entry.CurrentStatus;
            process.Exit(0);
            WaitUntil(() => task.Finished);

            Assert.Multiple(() =>
            {
                Assert.That(statusWhileRunning, Is.EqualTo(UninstallStatus.Uninstalling));
                Assert.That(entry.CurrentStatus, Is.EqualTo(UninstallStatus.Completed));
                Assert.That(process.WasKilled, Is.False);
            });
        }

        private static BulkUninstallConfiguration Quiet(bool retry = false)
        {
            return new BulkUninstallConfiguration(false, true, false, false, retry);
        }

        private static BulkUninstallConfiguration Loud()
        {
            return new BulkUninstallConfiguration(false, false, false, false, false);
        }

        private static BulkUninstallEntry CreateEntry(string name, UninstallerType kind = UninstallerType.InnoSetup, string command = @"C:\Apps\unins000.exe",
            string publisher = "", bool quiet = true, UninstallStatus status = UninstallStatus.Waiting)
        {
            var entry = new ApplicationUninstallerEntry
            {
                RawDisplayName = name,
                Publisher = publisher,
                UninstallerKind = kind,
                UninstallString = command,
                QuietUninstallString = command + " /VERYSILENT",
            };

            return new BulkUninstallEntry(entry, quiet, status);
        }

        private static BulkUninstallTask CreateTask(FakeProcessRunner runner, BulkUninstallConfiguration configuration, params BulkUninstallEntry[] entries)
        {
            return UninstallManager.CreateBulkUninstallTask(entries, configuration, runner);
        }

        private static void Run(FakeProcessRunner runner, BulkUninstallConfiguration configuration, params BulkUninstallEntry[] entries)
        {
            using var task = CreateTask(runner, configuration, entries);
            task.Start();
            WaitUntil(() => task.Finished);
        }

        private static void WaitUntil(Func<bool> condition)
        {
            Assert.That(SpinWait.SpinUntil(condition, Timeout), Is.True, "timed out");
        }
    }
}
