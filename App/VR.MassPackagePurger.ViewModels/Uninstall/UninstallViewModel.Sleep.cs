using System.Windows.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// BCU "Put PC to sleep when done": once the uninstallers finished (and the leftover search, if it runs), a 30-second
    /// countdown that can be cancelled, then sleep. The wizard waits on its page for the user's return.
    /// </summary>
    public partial class UninstallViewModel
    {
        private const int SleepDelaySeconds = 30;

        private DispatcherTimer? sleepTimer;

        [ObservableProperty]
        private bool sleepWhenDone;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsSleepCountdown), nameof(SleepCountdownText))]
        private int sleepSecondsLeft;

        public bool IsSleepCountdown => this.SleepSecondsLeft > 0;

        public string SleepCountdownText => Loc.Format("Wizard_SleepCountdown", this.SleepSecondsLeft);

        /// <summary>
        /// Called when the wizard reaches a page that waits for the user after an uninstall run.
        /// </summary>
        private void StartSleepCountdownIfWanted()
        {
            if (!this.SleepWhenDone || this.sleepTimer is not null || this.session is null)
                return;

            this.SleepSecondsLeft = SleepDelaySeconds;
            this.sleepTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            this.sleepTimer.Tick += this.OnSleepTick;
            this.sleepTimer.Start();
        }

        private void OnSleepTick(object? sender, EventArgs e)
        {
            this.SleepSecondsLeft--;

            if (this.SleepSecondsLeft > 0)
                return;

            this.StopSleepCountdown();
            this.SleepWhenDone = false;
            this.powerService.Sleep();
        }

        [RelayCommand]
        private void CancelSleep()
        {
            this.StopSleepCountdown();
            this.SleepWhenDone = false;
        }

        private void StopSleepCountdown()
        {
            if (this.sleepTimer is not null)
            {
                this.sleepTimer.Stop();
                this.sleepTimer.Tick -= this.OnSleepTick;
                this.sleepTimer = null;
            }

            this.SleepSecondsLeft = 0;
        }

        partial void OnStepChanged(UninstallStep value)
        {
            if (value is UninstallStep.Leftovers or UninstallStep.Done)
                this.StartSleepCountdownIfWanted();
        }
    }
}