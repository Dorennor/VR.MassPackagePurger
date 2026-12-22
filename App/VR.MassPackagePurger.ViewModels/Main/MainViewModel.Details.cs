using System.IO;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// App details: the slide-over panel, the docked pane, the Properties window, and the actions of the details view.
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>
        /// The app shown in the slide-over panel.
        /// </summary>
        [ObservableProperty]
        private AppItemViewModel? detailsApp;

        [ObservableProperty]
        private bool isDetailsOverlayOpen;

        public DetailsView DetailsViewMode => this.Settings.Interface.DetailsView;

        /// <summary>
        /// The docked pane is used and not hidden.
        /// </summary>
        public bool IsDetailsDocked => this.DetailsViewMode == DetailsView.Docked && this.ShowDetailsPane;

        public bool IsSlideOverMode => this.DetailsViewMode == DetailsView.SlideOver;

        public bool IsDockedMode => this.DetailsViewMode == DetailsView.Docked;

        public bool IsDetailsOffMode => this.DetailsViewMode == DetailsView.Off;

        /// <summary>
        /// Re-reads the details mode after Settings or the View menu changed it.
        /// </summary>
        public void OnDetailsViewChanged()
        {
            if (!this.IsSlideOverMode)
                this.IsDetailsOverlayOpen = false;

            this.OnPropertyChanged(nameof(this.DetailsViewMode));
            this.OnPropertyChanged(nameof(this.IsDetailsDocked));
            this.OnPropertyChanged(nameof(this.IsSlideOverMode));
            this.OnPropertyChanged(nameof(this.IsDockedMode));
            this.OnPropertyChanged(nameof(this.IsDetailsOffMode));
        }

        /// <summary>
        /// Shows the app's details the way Settings → Interface says.
        /// </summary>
        public void ShowDetailsFor(AppItemViewModel app)
        {
            switch (this.DetailsViewMode)
            {
                case DetailsView.SlideOver:
                    this.DetailsApp = app;
                    this.IsDetailsOverlayOpen = true;
                    break;

                case DetailsView.Docked:
                    this.SelectedApp = app;
                    this.ShowDetailsPane = true;
                    break;

                case DetailsView.Off:
                    this.propertiesDialogService.Show([app]);
                    break;

                default:
                    throw new System.ComponentModel.InvalidEnumArgumentException(nameof(this.DetailsViewMode), (int)this.DetailsViewMode, typeof(DetailsView));
            }
        }

        [RelayCommand]
        private void SetDetailsView(DetailsView mode)
        {
            this.Settings.Interface.DetailsView = mode;
            if (mode == DetailsView.Docked)
                this.ShowDetailsPane = true;

            this.OnDetailsViewChanged();
            this.SaveSettings();
        }

        [RelayCommand]
        private void ShowDetails()
        {
            if (this.GetTargets().FirstOrDefault() is { } app)
                this.ShowDetailsFor(app);
        }

        [RelayCommand]
        private void CloseDetails()
        {
            this.IsDetailsOverlayOpen = false;
        }

        [RelayCommand]
        private void HideDetailsPane()
        {
            this.ShowDetailsPane = false;
        }

        [RelayCommand]
        private void ShowProperties()
        {
            this.propertiesDialogService.Show(this.GetTargets());
        }

        [RelayCommand]
        private void ShowAppProperties(AppItemViewModel? app)
        {
            if (app is not null)
                this.propertiesDialogService.Show([app]);
        }

        [RelayCommand]
        private async Task UninstallAppAsync(AppItemViewModel? app)
        {
            if (app is null)
                return;

            this.IsDetailsOverlayOpen = false;
            await this.RunUninstallAsync([app], this.PreferQuietUninstall);
        }

        [RelayCommand]
        private void EditAppNote(AppItemViewModel? app)
        {
            if (app is not null)
                this.EditNotes([app]);
        }

        [RelayCommand]
        private async Task DisableAppAutostartAsync(AppItemViewModel? app)
        {
            if (app is not null)
                await this.DisableAutostartForAsync([app]);
        }

        [RelayCommand]
        private void OpenAppWebPage(AppItemViewModel? app)
        {
            if (app?.App.AboutUri is { } uri)
                this.TryRun(() => this.shellService.OpenUrl(uri.AbsoluteUri));
        }

        [RelayCommand]
        private void SearchAppOnline(AppItemViewModel? app)
        {
            if (app is null)
                return;

            var url = OnlineSearch.BuildUrl(SearchSite.Google, app.Name, app.App.TrimmedName);
            this.TryRun(() => this.shellService.OpenUrl(url));
        }

        /// <summary>
        /// Opens a folder, or the folder of a file (install source can be an .msi).
        /// </summary>
        [RelayCommand]
        private void OpenPath(DetailPath? path)
        {
            if (path is null)
                return;

            if (path.IsRegistry)
            {
                this.TryRun(() => this.shellService.OpenRegistryKey(path.Path));
                return;
            }

            var folder = path.Path;
            if (File.Exists(folder))
                folder = Path.GetDirectoryName(folder) ?? folder;

            this.TryRun(() => this.shellService.OpenFolder(folder));
        }

        [RelayCommand]
        private void CopyValue(string? text)
        {
            if (!string.IsNullOrEmpty(text))
                this.TryRun(() => this.shellService.CopyText(text));
        }
    }
}