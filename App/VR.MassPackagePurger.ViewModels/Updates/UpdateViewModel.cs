using System.IO;
using System.Net.Http;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using VR.MassPackagePurger.Interfaces.Updates;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Updates;

namespace VR.MassPackagePurger.ViewModels.Updates
{
    /// <summary>
    /// The update button in the header (hidden until there is a newer version) and Help → Check for updates.
    /// </summary>
    public partial class UpdateViewModel : ObservableObject
    {
        private readonly IUpdateService updateService;
        private readonly IDialogService dialogService;
        private readonly IShellService shellService;
        private readonly AppSettings settings;
        private readonly ILogger<UpdateViewModel> logger;
        private readonly Version current;
        private string? setupPath;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsAvailable), nameof(Text))]
        private AppUpdate? update;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Text))]
        private int percent;

        public UpdateViewModel(IUpdateService updateService, IDialogService dialogService, IShellService shellService, AppSettings settings, ILogger<UpdateViewModel> logger)
            : this(updateService, dialogService, shellService, settings, logger, Version.Parse(Main.MainViewModel.AppVersion))
        {
        }

        internal UpdateViewModel(IUpdateService updateService, IDialogService dialogService, IShellService shellService, AppSettings settings, ILogger<UpdateViewModel> logger,
            Version current)
        {
            this.updateService = updateService;
            this.dialogService = dialogService;
            this.shellService = shellService;
            this.settings = settings;
            this.logger = logger;
            this.current = current;
            this.UpdateCommand.PropertyChanged += (_, _) => this.OnPropertyChanged(nameof(this.Text));
        }

        /// <summary>
        /// The installer is ready: the window closes and calls <see cref="TryInstall"/>, or leaves it when it is busy.
        /// </summary>
        public event EventHandler? InstallRequested;

        public bool IsAvailable => this.Update is not null;

        public string Text
        {
            get
            {
                if (this.Update is null)
                    return string.Empty;

                if (this.setupPath is not null)
                    return Loc.Format("AppUpdate_Ready", this.Update.Version);

                if (this.UpdateCommand.IsRunning)
                    return Loc.Format("AppUpdate_Downloading", this.Update.Version, this.Percent);

                return Loc.Format("AppUpdate_Available", this.Update.Version);
            }
        }

        /// <summary>
        /// Quiet: without a connection nothing is shown.
        /// </summary>
        public async Task CheckAtStartAsync()
        {
            this.updateService.DeleteDownloads();

            if (!this.settings.Interface.CheckForUpdates)
                return;

            try
            {
                this.Update = await this.updateService.FindAsync(this.current, CancellationToken.None);
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                this.logger.LogWarning("Could not check for updates: {Reason}", ex.Message);
            }
        }

        /// <returns>False when the installer could not start: the app should come back.</returns>
        public bool TryInstall()
        {
            return this.Update is not null && this.setupPath is not null && this.updateService.TryInstall(this.Update, this.setupPath);
        }

        [RelayCommand]
        private async Task CheckAsync()
        {
            if (this.UpdateCommand.IsRunning)
                return;

            if (this.setupPath is null)
            {
                try
                {
                    this.Update = await this.updateService.FindAsync(this.current, CancellationToken.None);
                }
                catch (Exception ex) when (IsExpected(ex))
                {
                    this.ShowError(ex);

                    return;
                }
            }

            if (this.Update is null)
                this.dialogService.ShowInfo(Loc.Get("AppUpdate_Check"), Loc.Format("AppUpdate_None", this.current));
            else
                await this.UpdateCommand.ExecuteAsync(null);
        }

        /// <summary>
        /// Asks, downloads and installs; when the app was busy at the end, the next click installs.
        /// </summary>
        [RelayCommand]
        private async Task UpdateAsync()
        {
            if (this.Update is not { } found)
                return;

            if (this.setupPath is null && !await this.DownloadAsync(found))
                return;

            this.InstallRequested?.Invoke(this, EventArgs.Empty);
        }

        private async Task<bool> DownloadAsync(AppUpdate found)
        {
            var title = Loc.Format("AppUpdate_Available", found.Version);

            if (!this.updateService.CanInstall)
            {
                if (this.dialogService.Confirm(title, Loc.Format("AppUpdate_QuestionPortable", this.current), Loc.Get("AppUpdate_OpenPage"), found.Notes))
                    this.shellService.OpenUrl(found.Page.AbsoluteUri);

                return false;
            }

            if (!this.dialogService.Confirm(title, Loc.Format("AppUpdate_Question", this.current), Loc.Get("AppUpdate_Install"), found.Notes))
                return false;

            try
            {
                this.Percent = 0;
                this.setupPath = await this.updateService.DownloadAsync(found, new Progress<int>(value => this.Percent = value), CancellationToken.None);
                this.OnPropertyChanged(nameof(this.Text));

                return true;
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                this.ShowError(ex);

                return false;
            }
        }

        private void ShowError(Exception ex)
        {
            this.logger.LogWarning(ex, "The update failed");
            this.dialogService.ShowError(Loc.Get("AppUpdate_Check"), Loc.Get("AppUpdate_Failed"), ex.Message);
        }

        private static bool IsExpected(Exception ex)
        {
            return ex is HttpRequestException or IOException or UnauthorizedAccessException;
        }
    }
}
