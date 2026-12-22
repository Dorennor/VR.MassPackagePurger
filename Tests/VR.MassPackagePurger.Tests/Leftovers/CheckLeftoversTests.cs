using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Interfaces.History;
using VR.MassPackagePurger.Interfaces.Leftovers;
using VR.MassPackagePurger.Interfaces.Uninstall;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Leftovers;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.ViewModels;
using VR.MassPackagePurger.ViewModels.Apps;
using VR.MassPackagePurger.ViewModels.Leftovers;
using VR.MassPackagePurger.ViewModels.Uninstall;

namespace VR.MassPackagePurger.Tests.Leftovers
{
    [Apartment(ApartmentState.STA)]
    public class CheckLeftoversTests
    {
        [Test]
        public void LikelyLeavesUnlikelyAndSavesAlone()
        {
            var dialogs = InterfaceStub.Create<IDialogService>();
            using var viewModel = Create(dialogs, Row("sure", 5), Row("unsure", 0), Row("unlikely", -3), Row("saves", 9, true));

            viewModel.CheckLikelyLeftoversCommand.Execute(null);

            Assert.Multiple(() =>
            {
                Assert.That(GetChecked(viewModel), Is.EqualTo((string[])["sure", "unsure"]));
                Assert.That(InterfaceStub.GetCalls(dialogs), Is.Empty);
            });
        }

        [TestCase(true, 3)]
        [TestCase(false, 0)]
        public void EverythingAsksFirst(bool answer, int expected)
        {
            var dialogs = InterfaceStub.Create<IDialogService>((nameof(IDialogService.Confirm), answer));
            using var viewModel = Create(dialogs, Row("unsure", 0), Row("unlikely", -3), Row("saves", 9, true));

            viewModel.CheckEveryLeftoverCommand.Execute(null);

            Assert.Multiple(() =>
            {
                Assert.That(InterfaceStub.GetCalls(dialogs), Is.EqualTo((string[])[nameof(IDialogService.Confirm)]));
                Assert.That(GetChecked(viewModel).Count(name => name != "saves"), Is.EqualTo(Math.Min(expected, 2)));
                Assert.That(GetChecked(viewModel), Has.Count.EqualTo(expected));
                Assert.That(viewModel.ShowUnlikely, Is.EqualTo(answer));
            });
        }

        [Test]
        public async Task PermanentDeletionIsRefusedByDefault()
        {
            var dialogs = InterfaceStub.Create<IDialogService>((nameof(IDialogService.Confirm), false));
            using var viewModel = Create(dialogs, Row("network", 5, isPermanent: true));
            viewModel.CheckLikelyLeftoversCommand.Execute(null);

            await viewModel.RemoveLeftoversCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(InterfaceStub.GetCalls(dialogs), Is.EqualTo((string[])[nameof(IDialogService.Confirm)]));
                Assert.That(viewModel.ChangedAnything, Is.False);
                Assert.That(viewModel.IsLeftoversStep, Is.True);
            });
        }

        [Test]
        public async Task MissingBackupFolderDoesNotTrapTheWindow()
        {
            var dialogs = InterfaceStub.Create<IDialogService>();
            using var viewModel = Create(dialogs, Row("studio", 5));
            viewModel.CheckLikelyLeftoversCommand.Execute(null);

            await viewModel.RemoveLeftoversCommand.ExecuteAsync(null);

            Assert.Multiple(() =>
            {
                Assert.That(InterfaceStub.GetCalls(dialogs), Is.EqualTo((string[])[nameof(IDialogService.ShowError)]));
                Assert.That(viewModel.IsLeftoversStep, Is.True);
                Assert.That(GetChecked(viewModel), Is.EqualTo((string[])["studio"]));
            });
        }

        [Test]
        public async Task FailedSearchEndsInTheSummary()
        {
            using var viewModel = Create(InterfaceStub.Create<IDialogService>());
            viewModel.InitializeOrphanCleanup([], OrphanLocations.ProgramFiles);

            await viewModel.BeginAsync();

            Assert.Multiple(() =>
            {
                Assert.That(viewModel.IsDoneStep, Is.True);
                Assert.That(viewModel.SummaryDetails, Has.Count.EqualTo(1));
            });
        }

        [Test]
        public void SavesNeverStartChecked()
        {
            Assert.That(Row("saves", 20, true).IsChecked, Is.False);
        }

        private static List<string> GetChecked(UninstallViewModel viewModel)
        {
            return [.. viewModel.Leftovers.Where(row => row.IsChecked).Select(row => Path.GetFileName(row.Location))];
        }

        private static UninstallViewModel Create(IDialogService dialogs, params LeftoverRowViewModel[] rows)
        {
            var viewModel = new UninstallViewModel(
                InterfaceStub.Create<IUninstallRunner>(),
                InterfaceStub.Create<ILeftoverService>(
                    (nameof(ILeftoverService.RemoveAsync), Task.FromException<LeftoverRemovalResult>(new DirectoryNotFoundException("Q:"))),
                    (nameof(ILeftoverService.FindOrphansAsync), Task.FromException<LeftoverSearchResult>(new InvalidOperationException("broken")))),
                InterfaceStub.Create<IShellService>(),
                new AppSettings(),
                InterfaceStub.Create<IUninstallHooks>(),
                InterfaceStub.Create<IProcessInspector>((nameof(IProcessInspector.FindAsync), Task.FromResult<IReadOnlyList<RunningProcess>>([]))),
                dialogs,
                InterfaceStub.Create<IShutdownBlocker>(),
                InterfaceStub.Create<IUninstallDialogService>(),
                InterfaceStub.Create<IPropertiesDialogService>(),
                InterfaceStub.Create<IPowerService>(),
                InterfaceStub.Create<IHistoryStore>(),
                TimeProvider.System);

            foreach (var row in rows)
                viewModel.Leftovers.Add(row);

            return viewModel;
        }

        /// <summary>
        /// Starts unchecked whatever its score, to see what the buttons do.
        /// </summary>
        private static LeftoverRowViewModel Row(string name, int score, bool holdsSaves = false, bool isPermanent = false)
        {
            var leftover = new FileSystemLeftover(new DirectoryInfo(Path.Combine(@"C:\Made up", name)), null, LeftoverCategory.Files) { HoldsGameSaves = holdsSaves };
            leftover.Score.Add(new ScoreRecord(score, ScoreReason.ExactName));
            var row = new LeftoverRowViewModel(new(leftover) { AppName = "Studio", Category = "Files", Reasons = string.Empty, IsPermanent = isPermanent }, LeftoverConfidence.Good);

            if (!holdsSaves)
                row.IsChecked = false;

            return row;
        }
    }
}