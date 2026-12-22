using System.Globalization;
using System.IO;
using System.Windows.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Uninstall;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// One app in the uninstall wizard: how it looks in the list plus its live uninstall state.
    /// </summary>
    public partial class UninstallRowViewModel : ObservableObject
    {
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateText), nameof(StateBrush), nameof(IsRunning), nameof(CanRunAgain), nameof(CanSkip), nameof(IsWaiting))]
        private UninstallState state = UninstallState.Waiting;

        [ObservableProperty]
        private string? error;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ModeText))]
        private bool isQuiet;

        /// <summary>
        /// Confirm step: unchecked rows are dropped when the uninstall starts (BCU's confirmation list).
        /// </summary>
        [ObservableProperty]
        private bool isIncluded = true;

        /// <summary>
        /// Confirm step: run this one quietly (only offered when it can be).
        /// </summary>
        [ObservableProperty]
        private bool wantQuiet;

        public UninstallRowViewModel(InstalledApp app)
        {
            this.App = app;
            this.Display = new(app);
        }

        public InstalledApp App { get; }

        public bool CanBeQuiet => this.App.CanUninstallQuietly;

        public AppItemViewModel Display { get; }

        public string StateText => StateStyles.GetText(this.State);

        public Brush StateBrush => StateStyles.GetBrush(this.State);

        public bool IsRunning => this.State == UninstallState.Uninstalling;

        /// <summary>
        /// The live task entry behind the row (set once the uninstall started).
        /// </summary>
        public UninstallTaskItem? Item { get; private set; }

        /// <summary>
        /// BCU Id column: the order number in the run.
        /// </summary>
        public string IdText
        {
            get
            {
                if (this.Item is { } item)
                    return "#" + item.Id.ToString(CultureInfo.CurrentCulture);

                return string.Empty;
            }
        }

        /// <summary>
        /// BCU Quiet column, once running: " · quiet" or " · with its window".
        /// </summary>
        public string ModeText
        {
            get
            {
                if (this.Item is null)
                    return string.Empty;

                if (this.IsQuiet)
                    return " · " + Loc.Get("Wizard_ModeQuiet");

                return " · " + Loc.Get("Wizard_ModeLoud");
            }
        }

        public bool IsWaiting => this.State == UninstallState.Waiting;

        public bool CanRunAgain => this.Item is { CanRunAgain: true };

        public bool CanSkip => this.Item is { CanSkip: true };

        public bool HasInstallFolder => !string.IsNullOrWhiteSpace(this.App.InstallLocation) && Directory.Exists(this.App.InstallLocation);

        public void Update(UninstallTaskItem item)
        {
            this.Item = item;
            this.OnPropertyChanged(nameof(this.IdText));
            this.OnPropertyChanged(nameof(this.CanRunAgain));
            this.OnPropertyChanged(nameof(this.CanSkip));
            this.OnPropertyChanged(nameof(this.ModeText));
            this.State = item.State;
            this.Error = item.Error;
            this.IsQuiet = item.IsQuiet;
        }
    }
}