using System.Collections.ObjectModel;
using System.Globalization;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Interfaces;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// The small window shown while an uninstaller without a quiet mode is being clicked through.
    /// </summary>
    public partial class AutomationViewModel : ObservableObject
    {
        private static readonly TimeSpan SuccessDelay = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan FailureDelay = TimeSpan.FromSeconds(4);

        private readonly IUninstallAutomation automation;
        private readonly TimeProvider timeProvider;
        private long startedAt;
        private SynchronizationContext? context;

        [ObservableProperty]
        private string status = string.Empty;

        [ObservableProperty]
        private bool isFailed;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(StopCommand))]
        private bool isRunning = true;

        [ObservableProperty]
        private bool showUninstaller;

        public AutomationViewModel(IUninstallAutomation automation, TimeProvider timeProvider)
        {
            this.automation = automation;
            this.timeProvider = timeProvider;
            this.showUninstaller = !automation.HideUninstallerWindows;
            automation.Updated += this.OnUpdated;
        }

        /// <summary>
        /// Asks the window to close.
        /// </summary>
        public event EventHandler? CloseRequested;

        public ObservableCollection<string> Log { get; } = [];

        public string Target => this.automation.Target;

        /// <summary>
        /// The daemon works for the main window, so its own stays out of the way.
        /// </summary>
        public bool StartsMinimized => this.automation.IsDaemon;

        /// <summary>
        /// Call on the UI thread: updates come back to it.
        /// </summary>
        public void Start()
        {
            this.context = SynchronizationContext.Current;
            this.startedAt = this.timeProvider.GetTimestamp();
            this.automation.Start();
        }

        partial void OnShowUninstallerChanged(bool value)
        {
            this.automation.HideUninstallerWindows = !value;
        }

        [RelayCommand(CanExecute = nameof(IsRunning))]
        private void Stop()
        {
            this.IsRunning = false;
            this.Status = Loc.Get("Automation_Stopping");
            this.automation.Abort();
        }

        private void OnUpdated(object? sender, AutomationUpdate update)
        {
            if (this.context is null)
                this.Show(update);
            else
                this.context.Post(_ => this.Show(update), null);
        }

        private void Show(AutomationUpdate update)
        {
            var seconds = this.timeProvider.GetElapsedTime(this.startedAt).TotalSeconds.ToString("0", CultureInfo.CurrentCulture);
            this.Log.Add($"{seconds} s  {update.Message}");
            this.Status = update.Message;

            if (update.Kind == AutomationUpdateKind.Progress)
                return;

            this.IsRunning = false;
            this.IsFailed = update.Kind == AutomationUpdateKind.Failed;
            _ = this.CloseLaterAsync();
        }

        private async Task CloseLaterAsync()
        {
            var delay = SuccessDelay;

            if (this.IsFailed)
                delay = FailureDelay;

            await Task.Delay(delay, this.timeProvider);
            this.CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
