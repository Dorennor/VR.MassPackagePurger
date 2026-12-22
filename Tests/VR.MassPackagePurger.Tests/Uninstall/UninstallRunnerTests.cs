using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Services.Uninstall;
using VR.MassPackagePurger.Tests.Shared;

namespace VR.MassPackagePurger.Tests.Uninstall
{
    /// <summary>
    /// From the user's requests and settings to the commands that would run.
    /// </summary>
    public class UninstallRunnerTests
    {
        [Test]
        public void QuietOnlyWhereAskedAndAvailable()
        {
            var commands = Run(new AppSettings(), new(CreateApp("One"), true), new(CreateApp("Two", hasQuiet: false), true));

            Assert.That(commands, Is.EquivalentTo((string[])[@"C:\Apps\One.exe|/S", @"C:\Apps\Two.exe|"]));
        }

        [Test]
        public void EachAppKeepsItsOwnChoiceInAMixedRun()
        {
            var commands = Run(new AppSettings(), new(CreateApp("One"), true), new(CreateApp("Two"), false));

            Assert.That(commands, Is.EquivalentTo((string[])[@"C:\Apps\One.exe|/S", @"C:\Apps\Two.exe|"]));
        }

        [Test]
        public void RunAgainShowsTheUninstallerWindow()
        {
            var settings = new AppSettings();
            settings.Uninstall.KillStuckQuiet = false;
            settings.Uninstall.RetryFailedQuiet = false;
            settings.Uninstall.RunConcurrently = false;
            var second = new FakeProcess();
            var processes = new FakeProcessRunner();
            processes.OnStart = start =>
            {
                if (start.FileName.EndsWith("Two.exe", StringComparison.Ordinal))
                    return second;

                return FakeProcess.Exited(77);
            };
            using var session = new UninstallRunner(settings, processes, NullLoggerFactory.Instance).Start([new(CreateApp("One"), true), new(CreateApp("Two"), true)]);

            // The first one failed and the second one keeps the run open.
            WaitUntil(() => processes.Started.Count == 2);
            var isAccepted = session.RunAgain(session.Items[0]);
            second.Exit(0);
            WaitUntil(() => session.IsFinished);

            Assert.Multiple(() =>
            {
                Assert.That(isAccepted, Is.True);
                Assert.That(processes.Commands, Is.EqualTo((string[])[@"C:\Apps\One.exe|/S", @"C:\Apps\Two.exe|/S", @"C:\Apps\One.exe|"]));
            });
        }

        [TestCase(false, 0)]
        [TestCase(true, 1)]
        public void ProtectedAppRunsOnlyWhenProtectionIsIgnored(bool ignoreProtection, int expectedStarts)
        {
            var settings = new AppSettings();
            settings.Uninstall.IgnoreBcuProtection = ignoreProtection;
            var app = CreateApp("Protected");
            app.Entry.IsProtected = true;

            Assert.That(Run(settings, new UninstallRequest(app, true)), Has.Count.EqualTo(expectedStarts));
        }

        [Test]
        public void InvalidAppIsNotStarted()
        {
            var app = CreateApp("Broken");
            app.Entry.IsValid = false;

            Assert.That(Run(new AppSettings(), new UninstallRequest(app, true)), Is.Empty);
        }

        [Test]
        public void SimulationStartsNothing()
        {
            var settings = new AppSettings();
            settings.Uninstall.Simulate = true;

            Assert.That(Run(settings, new UninstallRequest(CreateApp("App"), true)), Is.Empty);
        }

        private static IReadOnlyList<string> Run(AppSettings settings, params UninstallRequest[] requests)
        {
            // The stall check only slows this down; it is not the subject here.
            settings.Uninstall.KillStuckQuiet = false;
            var processes = new FakeProcessRunner();
            using var session = new UninstallRunner(settings, processes, NullLoggerFactory.Instance).Start(requests);

            WaitUntil(() => session.IsFinished);

            return processes.Commands;
        }

        private static void WaitUntil(Func<bool> condition)
        {
            Assert.That(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(15)), Is.True, "timed out");
        }

        private static InstalledApp CreateApp(string name, bool hasQuiet = true)
        {
            var entry = new AppEntry
            {
                IsValid = true,
                UninstallerKind = UninstallerType.InnoSetup,
                UninstallString = $@"C:\Apps\{name}.exe",
            };

            if (hasQuiet)
                entry.QuietUninstallString = $@"C:\Apps\{name}.exe /S";

            return new InstalledApp(entry) { Name = name };
        }
    }
}
