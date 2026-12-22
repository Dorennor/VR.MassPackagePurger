using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.ViewModels.Updates;

namespace VR.MassPackagePurger.Tests.Updates
{
    public class UpdateViewModelTests
    {
        private readonly AppSettings settings = new();
        private FakeUpdates updates = null!;
        private FakeDialogs dialogs = null!;
        private FakeShell shell = null!;
        private UpdateViewModel viewModel = null!;
        private int installRequests;

        [SetUp]
        public void Create()
        {
            this.updates = new();
            this.dialogs = new();
            this.shell = new();
            this.installRequests = 0;
            this.settings.Interface.CheckForUpdates = true;
            this.viewModel = new(this.updates, this.dialogs, this.shell, this.settings, NullLogger<UpdateViewModel>.Instance, new(1, 0, 0));
            this.viewModel.InstallRequested += (_, _) => this.installRequests++;
        }

        [Test]
        public async Task StartShowsTheButtonAndAsksNothing()
        {
            await this.viewModel.CheckAtStartAsync();

            Assert.Multiple(() =>
            {
                Assert.That(this.viewModel.IsAvailable);
                Assert.That(this.viewModel.Text, Does.Contain("9.0.0"));
                Assert.That(this.dialogs.Shown, Is.Empty);
                Assert.That(this.updates.Calls, Is.EqualTo((string[])["find"]));
            });
        }

        [Test]
        public async Task StartIsQuietWithoutAConnection()
        {
            this.updates.Error = new HttpRequestException("No connection");

            await this.viewModel.CheckAtStartAsync();

            Assert.Multiple(() =>
            {
                Assert.That(this.viewModel.IsAvailable, Is.False);
                Assert.That(this.dialogs.Shown, Is.Empty);
            });
        }

        [Test]
        public async Task SwitchedOffNothingIsAskedAtStart()
        {
            this.settings.Interface.CheckForUpdates = false;

            await this.viewModel.CheckAtStartAsync();

            Assert.That(this.updates.Calls, Is.Empty);
        }

        [Test]
        public async Task ConfirmedUpdateIsDownloadedOnceAndInstalled()
        {
            await this.viewModel.CheckAtStartAsync();
            await this.viewModel.UpdateCommand.ExecuteAsync(null);

            // The app was busy: the second click goes on with the same file
            await this.viewModel.UpdateCommand.ExecuteAsync(null);
            var isStarted = this.viewModel.TryInstall();

            Assert.Multiple(() =>
            {
                Assert.That(this.installRequests, Is.EqualTo(2));
                Assert.That(isStarted);
                Assert.That(this.dialogs.Shown, Is.EqualTo((string[])["confirm"]));
                Assert.That(this.updates.Calls, Is.EqualTo((string[])["find", "download", "install setup.exe"]));
            });
        }

        [Test]
        public async Task CancelledUpdateDownloadsNothing()
        {
            this.dialogs.Answer = false;
            await this.viewModel.CheckAtStartAsync();

            await this.viewModel.UpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(this.updates.Calls, Is.EqualTo((string[])["find"]));
                Assert.That(this.installRequests, Is.Zero);
                Assert.That(this.viewModel.TryInstall(), Is.False);
            });
        }

        [Test]
        public async Task PortableCopyOpensThePage()
        {
            this.updates.CanInstall = false;

            await this.viewModel.CheckCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(this.shell.Urls, Is.EqualTo((string[])["https://github.com/page"]));
                Assert.That(this.updates.Calls, Is.EqualTo((string[])["find"]));
                Assert.That(this.installRequests, Is.Zero);
            });
        }

        [Test]
        public async Task MenuTellsThatThereIsNothingNewer()
        {
            this.updates.Latest = null;

            await this.viewModel.CheckCommand.ExecuteAsync(null);

            Assert.That(this.dialogs.Shown, Is.EqualTo((string[])["info"]));
        }

        [Test]
        public async Task FailedDownloadIsToldAndCanBeRepeated()
        {
            await this.viewModel.CheckAtStartAsync();
            this.updates.Error = new IOException("damaged");
            await this.viewModel.UpdateCommand.ExecuteAsync(null);
            this.updates.Error = null;
            await this.viewModel.UpdateCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(this.dialogs.Shown, Is.EqualTo((string[])["confirm", "error damaged", "confirm"]));
                Assert.That(this.installRequests, Is.EqualTo(1));
            });
        }
    }
}
