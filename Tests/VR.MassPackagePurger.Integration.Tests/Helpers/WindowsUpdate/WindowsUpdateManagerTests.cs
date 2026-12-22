using System.Runtime.InteropServices;

using VR.MassPackagePurger.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.WindowsUpdate
{
    /// <summary>
    /// Listing and uninstalling Windows updates on a fake agent: the searches made, what gets uninstalled, every result
    /// code. No real update is touched.
    /// </summary>
    public class WindowsUpdateManagerTests
    {
        private const string Id = "c01629fc-64ea-45f3-b7cb-cabc7d566933";

        private static readonly TimeSpan NoWait = TimeSpan.FromMilliseconds(1);

        private FakeWindowsUpdateAgent agent = null!;

        private StringWriter output = null!;

        [SetUp]
        public void CreateAgent()
        {
            this.agent = new FakeWindowsUpdateAgent();
            this.agent.Installed.Add(CreateUpdate(Id, "Security update KB0000001", true));
            this.agent.Installed.Add(CreateUpdate("a32ca1d0-ddd4-486b-b708-d941db4f1160", "Defender platform", false));
            this.output = new StringWriter();
        }

        [TearDown]
        public void DisposeOutput()
        {
            this.output.Dispose();
        }

        [Test]
        public void ListSearchesInstalledSoftwareUpdates()
        {
            var updates = this.Manager().ListInstalled();

            Assert.Multiple(() =>
            {
                Assert.That(updates, Has.Count.EqualTo(2));
                Assert.That(this.agent.Searches, Is.EqualTo((string[])["IsInstalled=1 and IsPresent=1 and Type='Software'"]));
            });
        }

        [Test]
        public void UninstallsExactlyTheChosenUpdate()
        {
            this.Manager().Uninstall(Id);

            Assert.Multiple(() =>
            {
                Assert.That(this.agent.Searches, Is.EqualTo((string[])[$"Type='Software' and IsInstalled=1 and UpdateID='{Id}' and IsPresent=1"]));
                Assert.That(this.agent.Uninstalled, Has.Count.EqualTo(1));
                Assert.That(this.agent.Uninstalled[0].Select(update => update.UpdateId), Is.EqualTo((string[])[Id]));
                Assert.That(this.output.ToString(), Does.Contain("Uninstalling Security update KB0000001..."));
                Assert.That(this.output.ToString(), Does.Contain("Uninstall successful"));
            });
        }

        [TestCase("x' or 1=1")]
        [TestCase("")]
        [TestCase("KB0000001")]
        public void NonGuidIdNeverReachesTheAgent(string updateId)
        {
            Assert.Throws<ArgumentException>(() => this.Manager().Uninstall(updateId));
            Assert.That(this.agent.Searches, Is.Empty);
        }

        [Test]
        public void UnknownUpdateIsNotFound()
        {
            var error = Assert.Throws<ArgumentException>(() => this.Manager().Uninstall("00000000-0000-0000-0000-000000000001"));

            Assert.Multiple(() =>
            {
                Assert.That(error?.Message, Is.EqualTo("Selected update was not found"));
                Assert.That(this.agent.Uninstalled, Is.Empty);
            });
        }

        [Test]
        public void NotUninstallableIsRefusedBeforeTheAgent()
        {
            var error = Assert.Throws<ArgumentException>(() => this.Manager().Uninstall("a32ca1d0-ddd4-486b-b708-d941db4f1160"));

            Assert.Multiple(() =>
            {
                Assert.That(error?.Message, Is.EqualTo("Selected update is not uninstallable"));
                Assert.That(this.agent.Uninstalled, Is.Empty);
            });
        }

        [Test]
        public void NotStartedIsAnArgumentError()
        {
            this.agent.Outcome = new UninstallOutcome(0, 0);

            Assert.Throws<ArgumentException>(() => this.Manager().Uninstall(Id));
        }

        [Test]
        public void FailedCarriesTheAgentsHresult()
        {
            this.agent.Outcome = new UninstallOutcome(4, unchecked((int)0x80240022));

            var error = Assert.Throws<COMException>(() => this.Manager().Uninstall(Id));

            Assert.That(error?.ErrorCode, Is.EqualTo(unchecked((int)0x80240022)));
        }

        [Test]
        public void AbortedIsACancel()
        {
            this.agent.Outcome = new UninstallOutcome(5, 0);

            Assert.Throws<OperationCanceledException>(() => this.Manager().Uninstall(Id));
        }

        [Test]
        public void SucceededWithErrorsCountsAsDone()
        {
            this.agent.Outcome = new UninstallOutcome(3, 0);

            this.Manager().Uninstall(Id);

            Assert.That(this.output.ToString(), Does.Contain("Uninstall successful"));
        }

        [Test]
        public void WaitsForABusyInstallerThatBecomesFree()
        {
            // 25 busy polls: BCU's helper threw "busy" here although the installer had become free.
            this.agent.BusyFor = 25;

            this.Manager().Uninstall(Id);

            Assert.That(this.agent.Uninstalled, Has.Count.EqualTo(1));
        }

        [Test]
        public void InstallerThatStaysBusyTimesOutWithoutUninstalling()
        {
            this.agent.BusyFor = -1;

            Assert.Throws<TimeoutException>(() => this.Manager().Uninstall(Id));
            Assert.That(this.agent.Uninstalled, Is.Empty);
        }

        private static InstalledUpdate CreateUpdate(string id, string title, bool uninstallable)
        {
            return new InstalledUpdate(id, 200, title, uninstallable, null, 0, 1000, new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc));
        }

        private WindowsUpdateManager Manager()
        {
            return new WindowsUpdateManager(this.agent, this.output, NoWait);
        }
    }
}