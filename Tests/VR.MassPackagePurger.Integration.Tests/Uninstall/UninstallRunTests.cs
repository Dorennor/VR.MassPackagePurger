using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Tests.Shared;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Integration.Tests.Uninstall
{
    /// <summary>
    /// A whole uninstall run on fake processes: what starts, how exit codes are read, waiting, retry, stopping.
    /// </summary>
    [Parallelizable(ParallelScope.Children)]
    public class UninstallRunTests
    {
        private const string QuietCommand = @"C:\Apps\unins000.exe|/VERYSILENT";
        private const string LoudCommand = @"C:\Apps\unins000.exe|";

        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

        [OneTimeTearDown]
        public void DeleteEmptyTestKey()
        {
            using var parent = Registry.CurrentUser.OpenSubKey(@"Software\VR.MassPackagePurger.Tests");

            if (parent is { SubKeyCount: 0, ValueCount: 0 })
                Registry.CurrentUser.DeleteSubKey(@"Software\VR.MassPackagePurger.Tests", false);
        }

        [Test]
        public void QuietRunStartsTheQuietCommandOnceWithLowPriority()
        {
            var runner = new FakeProcessRunner();
            var process = FakeProcess.Exited(0);
            runner.OnStart = _ => process;
            var entry = CreateEntry("App", quiet: true);

            Run(runner, Quiet(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[QuietCommand]));
                Assert.That(process.HasLowPriority, Is.True);
                Assert.That(entry.State, Is.EqualTo(UninstallState.Completed));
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
        public void LoudEntryStaysLoudInAQuietTask()
        {
            var runner = new FakeProcessRunner();
            var process = FakeProcess.Exited(0);
            runner.OnStart = _ => process;

            Run(runner, Quiet(), CreateEntry("App"));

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

            Run(runner, new UninstallRunOptions { Simulate = true }, entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.Empty);
                Assert.That(entry.State, Is.EqualTo(UninstallState.Completed));
            });
        }

        [TestCase(UninstallState.Protected)]
        [TestCase(UninstallState.Invalid)]
        public void EntriesThatDoNotWaitAreNeverStarted(UninstallState status)
        {
            var runner = new FakeProcessRunner();
            var skipped = CreateEntry("Protected", status: status);
            var normal = CreateEntry("Normal", command: @"C:\Other\unins000.exe");

            Run(runner, Loud(), skipped, normal);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[@"C:\Other\unins000.exe|"]));
                Assert.That(skipped.State, Is.EqualTo(status));
            });
        }

        // 1602: cancelled in the MSI dialog, 3010 / 1641: removed, Windows has to restart; NSIS, simple delete and Inno Setup return 1 (NSIS also 2) on cancel; 1627 is fine for NSIS.
        [TestCase(UninstallerType.InnoSetup, 0, UninstallState.Completed)]
        [TestCase(UninstallerType.InnoSetup, 1, UninstallState.Skipped)]
        [TestCase(UninstallerType.InnoSetup, 5, UninstallState.Failed)]
        [TestCase(UninstallerType.InnoSetup, 1602, UninstallState.Failed)]
        [TestCase(UninstallerType.InnoSetup, -1073741510, UninstallState.Skipped)]
        [TestCase(UninstallerType.Msiexec, 1602, UninstallState.Skipped)]
        [TestCase(UninstallerType.Msiexec, 1603, UninstallState.Failed)]
        [TestCase(UninstallerType.Msiexec, 3010, UninstallState.Completed)]
        [TestCase(UninstallerType.Msiexec, 1641, UninstallState.Completed)]
        [TestCase(UninstallerType.Nsis, 1, UninstallState.Skipped)]
        [TestCase(UninstallerType.Nsis, 2, UninstallState.Skipped)]
        [TestCase(UninstallerType.Nsis, 1627, UninstallState.Completed)]
        [TestCase(UninstallerType.SimpleDelete, 1, UninstallState.Skipped)]
        public void ExitCodeDecidesTheStatus(UninstallerType kind, int exitCode, UninstallState expected)
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(exitCode) };
            var entry = CreateEntry("App", kind);

            Run(runner, Loud(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(entry.State, Is.EqualTo(expected));
                Assert.That(entry.Error is null, Is.EqualTo(expected == UninstallState.Completed));
                Assert.That(runner.Started, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void CancelledInnoSetupIsNotAskedAgain()
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(1) };
            var entry = CreateEntry("App");

            Run(runner, Quiet(retry: true), entry);

            Assert.Multiple(() =>
            {
                Assert.That(entry.State, Is.EqualTo(UninstallState.Skipped));
                Assert.That(runner.Started, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void NobodyCancelsAQuietInnoSetup()
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(1) };
            var entry = CreateEntry("App", quiet: true);

            Run(runner, Quiet(), entry);

            Assert.That(entry.State, Is.EqualTo(UninstallState.Failed));
        }

        [Test]
        public void FailedQuietRunIsRetriedOnce()
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(77) };
            var entry = CreateEntry("App", quiet: true);

            Run(runner, Quiet(retry: true), entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[QuietCommand, QuietCommand]));
                Assert.That(entry.State, Is.EqualTo(UninstallState.Failed));
            });
        }

        // NSIS returns 0 at once even when nothing was removed: what is left decides (loud: cancelled, quiet: failed).
        [TestCase(UninstallerType.Nsis, false, true, true, UninstallState.Skipped)]
        [TestCase(UninstallerType.Nsis, true, true, true, UninstallState.Failed)]
        [TestCase(UninstallerType.Nsis, true, false, false, UninstallState.Completed)]
        [TestCase(UninstallerType.Nsis, false, true, false, UninstallState.Completed)]
        [TestCase(UninstallerType.Nsis, false, false, true, UninstallState.Completed)]
        [TestCase(UninstallerType.Nsis, false, false, false, UninstallState.Completed)]
        [TestCase(UninstallerType.InnoSetup, false, true, true, UninstallState.Completed)]
        public void NsisWithEverythingStillInPlaceRemovedNothing(UninstallerType kind, bool quiet, bool keyStays, bool fileStays, UninstallState expected)
        {
            var id = Guid.NewGuid().ToString("N");
            var keyPath = @"Software\VR.MassPackagePurger.Tests\" + id;
            var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "MppBulk_" + id)).FullName;
            var uninstaller = Path.Combine(folder, "uninst.exe");
            File.WriteAllText(uninstaller, "MZ Nullsoft fake");
            Registry.CurrentUser.CreateSubKey(keyPath).Dispose();

            try
            {
                var runner = new FakeProcessRunner();
                runner.OnStart = _ =>
                {
                    if (!keyStays)
                        Registry.CurrentUser.DeleteSubKey(keyPath);

                    if (!fileStays)
                        File.Delete(uninstaller);

                    return FakeProcess.Exited(0);
                };
                var entry = CreateEntry("App", kind, uninstaller, quiet: quiet);
                entry.App.IsRegistered = true;
                entry.App.RegistryPath = @"HKEY_CURRENT_USER\" + keyPath;

                var configuration = Loud();
                var arguments = string.Empty;

                if (quiet)
                {
                    configuration = Quiet();
                    arguments = "/VERYSILENT";
                }

                Run(runner, configuration, entry);

                Assert.Multiple(() =>
                {
                    Assert.That(runner.Commands, Is.EqualTo((string[])[uninstaller + "|" + arguments]));
                    Assert.That(entry.State, Is.EqualTo(expected));
                });
            }
            finally
            {
                Registry.CurrentUser.DeleteSubKey(keyPath, false);
                Directory.Delete(folder, true);
            }
        }

        // MsiExec returns 0 after a change or repair too: the "{product code}" key tells whether the product is gone.
        [TestCase(false, true, true, UninstallState.Skipped)]
        [TestCase(true, true, true, UninstallState.Failed)]
        [TestCase(false, false, true, UninstallState.Completed)]
        [TestCase(false, true, false, UninstallState.Completed)]
        public void MsiWithItsProductKeyStillThereRemovedNothing(bool quiet, bool keyStays, bool isProductKey, UninstallState expected)
        {
            var code = Guid.NewGuid();
            var keyName = code.ToString("B");

            if (!isProductKey)
                keyName = "App_" + keyName;

            var keyPath = @"Software\VR.MassPackagePurger.Tests\" + keyName;
            Registry.CurrentUser.CreateSubKey(keyPath).Dispose();

            try
            {
                var runner = new FakeProcessRunner();
                runner.OnStart = _ =>
                {
                    if (!keyStays)
                        Registry.CurrentUser.DeleteSubKey(keyPath);

                    return FakeProcess.Exited(0);
                };
                var entry = CreateEntry("App", UninstallerType.Msiexec, quiet: quiet);
                entry.App.IsRegistered = true;
                entry.App.BundleProviderKey = code;
                entry.App.RegistryKeyName = keyName;
                entry.App.RegistryPath = @"HKEY_CURRENT_USER\" + keyPath;

                var configuration = Loud();

                if (quiet)
                    configuration = Quiet();

                Run(runner, configuration, entry);

                Assert.That(entry.State, Is.EqualTo(expected));
            }
            finally
            {
                Registry.CurrentUser.DeleteSubKeyTree(keyPath, false);
            }
        }

        [Test]
        public void FailedLoudNsisIsNotRepeatedWithoutTheRetrySetting()
        {
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(77) };
            var entry = CreateEntry("App", UninstallerType.Nsis);

            Run(runner, Loud(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])[LoudCommand]));
                Assert.That(entry.State, Is.EqualTo(UninstallState.Failed));
            });
        }

        [Test]
        public void ProcessThatCannotStartFailsTheEntry()
        {
            var runner = new FakeProcessRunner { OnStart = _ => throw new System.ComponentModel.Win32Exception(2) };
            var entry = CreateEntry("App");

            Run(runner, Loud(), entry);

            Assert.Multiple(() =>
            {
                Assert.That(entry.State, Is.EqualTo(UninstallState.Failed));
                Assert.That(entry.Error, Is.Not.Empty);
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
            entry.App.InstallLocation = @"C:\Apps\App";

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
            entry.Kill();
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(parent.WasKilled, Is.True);
                Assert.That(child.WasKilled, Is.True);
                Assert.That(unrelated.WasKilled, Is.False);
                Assert.That(entry.State, Is.EqualTo(UninstallState.Skipped));
            });
        }

        [Test]
        public void StopAfterCurrentWaitsForTheRunningOne()
        {
            var process = new FakeProcess();
            var runner = new FakeProcessRunner { OnStart = _ => process };
            var first = CreateEntry("First");
            var second = CreateEntry("Second");
            using var task = CreateTask(runner, Loud(), first, second);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            task.StopAfterCurrent();
            WaitUntil(() => second.State == UninstallState.Skipped);
            var isFinishedEarly = task.IsFinished;
            process.Exit(0);
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(isFinishedEarly, Is.False);
                Assert.That(runner.Started, Has.Count.EqualTo(1));
                Assert.That(process.WasKilled, Is.False);
                Assert.That(first.State, Is.EqualTo(UninstallState.Completed));
            });
        }

        [Test]
        public void SkippedOneGoesOnAloneAndIsNotKilled()
        {
            var process = new FakeProcess();
            var runner = new FakeProcessRunner { OnStart = _ => process };
            var entry = CreateEntry("App");
            using var task = CreateTask(runner, Loud(), entry);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            entry.Skip();
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(entry.State, Is.EqualTo(UninstallState.Skipped));
                Assert.That(process.WasKilled, Is.False);
            });
        }

        /// <summary>
        /// BCU started it but counted it as skipped at once.
        /// </summary>
        [Test]
        public void SkippedWhileWaitingThenRunAgainIsReallyWaitedFor()
        {
            var busy = new FakeProcess();
            var again = new FakeProcess();
            var runner = new FakeProcessRunner();
            runner.OnStart = _ =>
            {
                if (runner.Started.Count == 1)
                    return busy;

                return again;
            };
            var second = CreateEntry("Second");
            using var task = CreateTask(runner, Loud(), CreateEntry("First"), second);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            second.Skip();
            var isAccepted = second.RunAgain();
            busy.Exit(0);
            WaitUntil(() => runner.Started.Count == 2);
            Thread.Sleep(1300);
            var stateWhileRunning = second.State;
            again.Exit(0);
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(isAccepted, Is.True);
                Assert.That(stateWhileRunning, Is.EqualTo(UninstallState.Uninstalling));
                Assert.That(second.State, Is.EqualTo(UninstallState.Completed));
            });
        }

        [Test]
        public void PausedOneThatIsSkippedNeverStarts()
        {
            var runner = new FakeProcessRunner();
            var entry = CreateEntry("App");
            using var task = CreateTask(runner, Loud(), entry);

            entry.Pause();
            task.Start();
            entry.Skip();
            entry.Resume();
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Started, Is.Empty);
                Assert.That(entry.State, Is.EqualTo(UninstallState.Skipped));
            });
        }

        [Test]
        public void RemovedByHandCountsAsCompleted()
        {
            var runner = new FakeProcessRunner();
            var entry = CreateEntry("App");
            using var task = CreateTask(runner, Loud(), entry);

            entry.Pause();
            task.Start();
            entry.MarkRemoved();
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Started, Is.Empty);
                Assert.That(entry.State, Is.EqualTo(UninstallState.Completed));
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
            using var task = CreateTask(runner, new() { MaxAtOnce = 2 }, first, second);

            task.Start();
            WaitUntil(() => runner.Started.Count == expectedAtOnce);
            // Several rounds of the task's 500 ms loop: enough to start the other one if it were allowed.
            Thread.Sleep(1600);
            var atOnce = runner.Started.Count;

            WaitUntil(() =>
            {
                lock (processes)
                    processes.ForEach(process => process.Exit(0));

                return task.IsFinished;
            });

            Assert.Multiple(() =>
            {
                Assert.That(atOnce, Is.EqualTo(expectedAtOnce));
                Assert.That(runner.Started, Has.Count.EqualTo(2));
            });
        }

        private static void AssertWaitsFor(FakeProcess process, FakeProcessRunner runner, UninstallJob entry)
        {
            using var task = CreateTask(runner, Loud(), entry);

            task.Start();
            WaitUntil(() => runner.Started.Count == 1);
            Thread.Sleep(1500);
            var statusWhileRunning = entry.State;
            process.Exit(0);
            WaitUntil(() => task.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(statusWhileRunning, Is.EqualTo(UninstallState.Uninstalling));
                Assert.That(entry.State, Is.EqualTo(UninstallState.Completed));
                Assert.That(process.WasKilled, Is.False);
            });
        }

        private static UninstallRunOptions Quiet(bool retry = false)
        {
            return new() { RetryFailed = retry };
        }

        private static UninstallRunOptions Loud()
        {
            return new();
        }

        private static UninstallJob CreateEntry(string name, UninstallerType kind = UninstallerType.InnoSetup, string command = @"C:\Apps\unins000.exe",
            string publisher = "", bool quiet = false, UninstallState status = UninstallState.Waiting)
        {
            var entry = new AppEntry
            {
                RawDisplayName = name,
                Publisher = publisher,
                UninstallerKind = kind,
                UninstallString = command,
                QuietUninstallString = command + " /VERYSILENT",
            };

            return new UninstallJob(entry, quiet, status);
        }

        private static UninstallRun CreateTask(FakeProcessRunner runner, UninstallRunOptions configuration, params UninstallJob[] entries)
        {
            return new UninstallRun(entries, configuration, runner, new FakeClickThrough(), NullLogger<UninstallRun>.Instance);
        }

        private static void Run(FakeProcessRunner runner, UninstallRunOptions configuration, params UninstallJob[] entries)
        {
            using var task = CreateTask(runner, configuration, entries);
            task.Start();
            WaitUntil(() => task.IsFinished);
        }

        private static void WaitUntil(Func<bool> condition)
        {
            Assert.That(SpinWait.SpinUntil(condition, Timeout), Is.True, "timed out");
        }
    }
}