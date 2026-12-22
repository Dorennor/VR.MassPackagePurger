using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Security;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Settings;
using VR.MassPackagePurger.Models.Uninstall;
using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// BCU's "Basic / Advanced operations" (context menu, menu bar, hotkeys). They act on the checked apps; a right-click on
    /// an unchecked row acts on that row alone (BCU would add it to the checked ones), and without checked apps on the
    /// selected row.
    /// </summary>
    public partial class MainViewModel
    {
        [ObservableProperty]
        private bool hasTargets;

        [ObservableProperty]
        private bool hasSingleTarget;

        [ObservableProperty]
        private bool canModify;

        [ObservableProperty]
        private bool canUseMsiExec;

        [ObservableProperty]
        private bool canOpenInstallFolder;

        [ObservableProperty]
        private bool canOpenUninstallerFolder;

        [ObservableProperty]
        private bool canOpenSourceFolder;

        [ObservableProperty]
        private bool canOpenWebPage;

        [ObservableProperty]
        private bool canCopyProductCode;

        [ObservableProperty]
        private bool canUseRegistry;

        [ObservableProperty]
        private bool canRename;

        [ObservableProperty]
        private bool canDisableAutostart;

        [ObservableProperty]
        private bool canExportStoreScript;

        [ObservableProperty]
        private bool hasExecutables;

        [ObservableProperty]
        private bool hasOwnershipFolders;

        /// <summary>
        /// The row the context menu was opened on; null for the menu bar and hotkeys.
        /// </summary>
        public AppItemViewModel? ContextRow { get; set; }

        public ObservableCollection<string> TargetExecutables { get; } = [];

        public ObservableCollection<string> OwnershipFolders { get; } = [];

        public IReadOnlyList<SearchSite> SearchSites { get; } = Enum.GetValues<SearchSite>();

        /// <summary>
        /// Updates which menu items are enabled and fills the Run / Take ownership submenus; called when a menu opens.
        /// </summary>
        public void RefreshMenuState()
        {
            var targets = this.GetTargets();
            var single = targets.Count == 1;
            var first = targets.FirstOrDefault();

            this.HasTargets = targets.Count > 0;
            this.HasSingleTarget = single;
            this.CanModify = single && !string.IsNullOrEmpty(first!.ModifyPath);
            this.CanUseMsiExec = single && !string.IsNullOrEmpty(first!.ProductCode);
            this.CanCopyProductCode = targets.Any(app => !string.IsNullOrEmpty(app.ProductCode));
            this.CanOpenInstallFolder = targets.Any(app => Directory.Exists(app.InstallLocation));
            this.CanOpenUninstallerFolder = targets.Any(app => Directory.Exists(app.UninstallerLocation));
            this.CanOpenSourceFolder = targets.Any(app => GetSourceFolder(app) is not null);
            this.CanOpenWebPage = targets.Any(app => app.App.AboutUri is not null);
            this.CanUseRegistry = targets.Any(app => app.App.IsRegistered && !string.IsNullOrEmpty(app.RegistryPath));
            this.CanRename = single && first!.App.IsRegistered;
            this.CanDisableAutostart = targets.Any(app => app.App.EnabledStartupEntryCount > 0);
            this.CanExportStoreScript = targets.Any(app => app.App.Source == AppSource.Store);

            this.TargetExecutables.Clear();
            if (single)
            {
                foreach (var file in this.appActions.GetExecutables(first!.App))
                    this.TargetExecutables.Add(file);
            }

            this.OwnershipFolders.Clear();
            foreach (var folder in this.appActions.GetOwnershipFolders(targets.Select(app => app.App)))
                this.OwnershipFolders.Add(folder);

            this.HasExecutables = this.TargetExecutables.Count > 0;
            this.HasOwnershipFolders = this.OwnershipFolders.Count > 0;
        }

        /// <summary>
        /// Double-click on a row, as set in Settings → Interface.
        /// </summary>
        public async Task OnRowDoubleClickAsync(AppItemViewModel row)
        {
            switch (this.Settings.Interface.DoubleClick)
            {
                case DoubleClickAction.ToggleCheck:
                    row.IsChecked = !row.IsChecked;
                    break;

                case DoubleClickAction.Uninstall:
                    await this.RunUninstallAsync([row], this.PreferQuietUninstall);
                    break;

                case DoubleClickAction.OpenInstallFolder:
                    this.shellService.OpenFolder(row.InstallLocation);
                    break;

                case DoubleClickAction.ShowDetails:
                    this.ShowDetailsFor(row);
                    break;

                case DoubleClickAction.OpenProperties:
                    this.propertiesDialogService.Show([row]);
                    break;

                case DoubleClickAction.DoNothing:
                    break;

                default:
                    throw new InvalidEnumArgumentException(nameof(this.Settings.Interface.DoubleClick), (int)this.Settings.Interface.DoubleClick, typeof(DoubleClickAction));
            }
        }

        partial void OnSelectedAppChanged(AppItemViewModel? value)
        {
            this.RefreshTargetState();
        }

        partial void OnCheckedCountChanged(int value)
        {
            this.RefreshTargetState();
        }

        /// <summary>
        /// Cheap update of the menu bar's operation menus (enabled when anything is checked or selected) and of the
        /// toolbar's Modify button (one target with a change command).
        /// </summary>
        private void RefreshTargetState()
        {
            this.ContextRow = null;

            var targets = this.GetTargets();
            this.HasTargets = targets.Count > 0;
            this.CanModify = targets.Count == 1 && !string.IsNullOrEmpty(targets[0].ModifyPath);
        }

        private List<AppItemViewModel> GetTargets()
        {
            if (this.ContextRow is { IsChecked: false } row)
                return [row];

            var checkedApps = this.Apps.Where(app => app.IsChecked).ToList();
            if (checkedApps.Count > 0)
                return checkedApps;

            // Check boxes off (BCU "Select using checkboxes"): the selected rows are the targets.
            if (!this.UseCheckboxes && this.SelectedRows.Count > 0)
                return [.. this.SelectedRows];

            if (this.SelectedApp is { } selected)
                return [selected];

            return [];
        }

        private static string? GetSourceFolder(AppItemViewModel app)
        {
            var source = app.InstallSource;
            if (string.IsNullOrWhiteSpace(source))
                return null;

            if (Directory.Exists(source))
                return source;

            if (File.Exists(source))
                return Path.GetDirectoryName(source);

            return null;
        }

        private static string NameList(IEnumerable<AppItemViewModel> apps)
        {
            return string.Join(Environment.NewLine, apps.Select(app => "• " + app.Name));
        }

        private static bool IsActionError(Exception ex)
        {
            return ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException
                or SecurityException or ArgumentException or FormatException;
        }

        private bool TryRun(Action action)
        {
            try
            {
                action();

                return true;
            }
            catch (Exception ex) when (IsActionError(ex))
            {
                this.dialogService.ShowError(Loc.Get("Action_ErrorTitle"), ex.Message);

                return false;
            }
        }

        private async Task RunUninstallAsync(IReadOnlyList<AppItemViewModel> targets, bool quiet)
        {
            if (targets.Count == 0)
                return;

            var all = this.Apps.Select(app => app.App).ToList();
            var changed = this.uninstallDialogService.Run([.. targets.Select(app => app.App)], all, quiet);

            if (changed)
                await this.ReloadAsync();
        }

        [RelayCommand]
        private async Task UninstallTargetsAsync()
        {
            await this.RunUninstallAsync(this.GetTargets(), this.PreferQuietUninstall);
        }

        [RelayCommand]
        private async Task UninstallTargetsQuietlyAsync()
        {
            await this.RunUninstallAsync(this.GetTargets(), true);
        }

        [RelayCommand]
        private void Modify()
        {
            var targets = this.GetTargets();
            if (targets.Count == 1)
                this.TryRun(() => this.appActions.Modify(targets[0].App));
        }

        [RelayCommand]
        private void CopyFullInfo()
        {
            this.CopyLines(this.GetTargets(), app => AppInfoText.ToLine(app.App));
        }

        [RelayCommand]
        private void CopyName()
        {
            this.CopyLines(this.GetTargets(), app => app.Name);
        }

        [RelayCommand]
        private void CopyProductCode()
        {
            this.CopyLines(this.GetTargets(), app => app.ProductCode);
        }

        [RelayCommand]
        private void CopyRegistryPath()
        {
            this.CopyLines(this.GetTargets(), app => app.RegistryPath);
        }

        [RelayCommand]
        private void CopyUninstallString()
        {
            this.CopyLines(this.GetTargets(), app => app.UninstallString);
        }

        /// <summary>
        /// BCU "Copy to clipboard → Advanced": pattern window with {Property} placeholders.
        /// </summary>
        [RelayCommand]
        private void CopyAdvanced()
        {
            this.copyPatternDialogService.Show([.. this.GetTargets().Select(app => app.App)]);
        }

        private void CopyLines(IEnumerable<AppItemViewModel> apps, Func<AppItemViewModel, string> getText)
        {
            var lines = apps.Select(getText).Where(text => !string.IsNullOrEmpty(text));
            this.TryRun(() => this.shellService.CopyText(string.Join(Environment.NewLine, lines)));
        }

        [RelayCommand]
        private void OpenTargetInstallFolders()
        {
            foreach (var app in this.GetTargets())
                this.TryRun(() => this.shellService.OpenFolder(app.InstallLocation));
        }

        [RelayCommand]
        private void OpenTargetUninstallerFolders()
        {
            foreach (var app in this.GetTargets())
                this.TryRun(() => this.shellService.OpenFolder(app.UninstallerLocation));
        }

        [RelayCommand]
        private void OpenTargetSourceFolders()
        {
            foreach (var app in this.GetTargets())
            {
                if (GetSourceFolder(app) is { } folder)
                    this.TryRun(() => this.shellService.OpenFolder(folder));
            }
        }

        [RelayCommand]
        private void OpenWebPages()
        {
            foreach (var app in this.GetTargets())
            {
                if (app.App.AboutUri is { } uri)
                    this.TryRun(() => this.shellService.OpenUrl(uri.AbsoluteUri));
            }
        }

        [RelayCommand]
        private void SearchOnline(SearchSite site)
        {
            var targets = this.GetTargets();
            if (targets.Count == 0)
                return;

            if (targets.Count > 1 && !this.dialogService.Confirm(Loc.Get("Search_Title"), Loc.Format("Search_Confirm", targets.Count, site),
                Loc.Get("Search_Open"), NameList(targets)))
            {
                return;
            }

            foreach (var app in targets)
            {
                var url = OnlineSearch.BuildUrl(site, app.Name, app.App.TrimmedName);
                this.TryRun(() => this.shellService.OpenUrl(url));
            }
        }

        [RelayCommand]
        private void RunExecutable(string? path)
        {
            if (path is not null)
                this.TryRun(() => this.shellService.StartFile(path));
        }

        [RelayCommand]
        private void EditNote()
        {
            this.EditNotes(this.GetTargets());
        }

        private void EditNotes(IReadOnlyList<AppItemViewModel> targets)
        {
            if (targets.Count == 0)
                return;

            var message = Loc.Format("Note_Message", targets.Count);
            if (targets.Count == 1)
                message = Loc.Format("Note_MessageOne", targets[0].Name);

            var text = this.dialogService.AskText(Loc.Get("Note_Title"), message, targets[0].Note, true);
            if (text is null)
                return;

            text = text.Trim();

            foreach (var app in targets)
            {
                app.Note = text;

                if (text.Length == 0)
                    this.Settings.Notes.Remove(app.App.Key);
                else
                    this.Settings.Notes[app.App.Key] = text;
            }

            this.SaveSettings();
        }

        [RelayCommand]
        private void RunMsiExec(MsiAction action)
        {
            var targets = this.GetTargets();
            if (targets.Count == 1)
                this.TryRun(() => this.appActions.RunMsiExec(targets[0].App, action));
        }

        [RelayCommand]
        private async Task RenameAsync()
        {
            var targets = this.GetTargets();
            if (targets.Count != 1)
                return;

            var app = targets[0];
            if (app.App.IsProtected && !this.Settings.Uninstall.IgnoreBcuProtection)
            {
                this.dialogService.ShowError(Loc.Get("Rename_Title"), Loc.Format("Action_Protected", app.Name));
                return;
            }

            var name = this.dialogService.AskText(Loc.Get("Rename_Title"), Loc.Format("Rename_Message", app.Name), app.Name);
            if (name is null || name.Trim() == app.Name)
                return;

            var renamed = false;
            if (!this.TryRun(() => renamed = this.appActions.Rename(app.App, name)))
                return;

            if (!renamed)
            {
                this.dialogService.ShowError(Loc.Get("Rename_Title"), Loc.Get("Rename_Invalid"));
                return;
            }

            await this.ReloadAsync();
        }

        [RelayCommand]
        private async Task DisableAutostartAsync()
        {
            await this.DisableAutostartForAsync(this.GetTargets());
        }

        private async Task DisableAutostartForAsync(IReadOnlyList<AppItemViewModel> apps)
        {
            var targets = apps.Where(app => app.App.EnabledStartupEntryCount > 0).ToList();
            if (targets.Count == 0)
                return;

            var count = 0;
            if (this.TryRun(() => count = this.appActions.DisableAutostart(targets.Select(app => app.App))))
                this.dialogService.ShowInfo(Loc.Get("Autostart_Title"), Loc.Format("Autostart_Done", count), NameList(targets));

            await this.ReloadAsync();
        }

        [RelayCommand]
        private async Task DeleteRegistryKeysAsync()
        {
            var targets = this.GetTargets().Where(app => app.App.IsRegistered && !string.IsNullOrEmpty(app.RegistryPath)).ToList();

            var skipped = new List<AppItemViewModel>();
            if (!this.Settings.Uninstall.IgnoreBcuProtection)
            {
                skipped = [.. targets.Where(app => app.App.IsProtected)];
                targets = [.. targets.Except(skipped)];
            }

            if (targets.Count == 0)
            {
                if (skipped.Count > 0)
                    this.dialogService.ShowError(Loc.Get("DeleteKey_Title"), Loc.Format("Action_Protected", skipped[0].Name));

                return;
            }

            var message = Loc.Format("DeleteKey_Confirm", targets.Count);
            if (skipped.Count > 0)
                message += Environment.NewLine + Environment.NewLine + Loc.Format("DeleteKey_Skipped", skipped.Count);

            if (!this.dialogService.Confirm(Loc.Get("DeleteKey_Title"), message, Loc.Get("DeleteKey_Ok"), NameList(targets), true))
                return;

            foreach (var app in targets)
                this.TryRun(() => this.appActions.DeleteRegistryKey(app.App));

            await this.ReloadAsync();
        }

        [RelayCommand]
        private void BackupRegistry()
        {
            var targets = this.GetTargets().Where(app => app.App.IsRegistered && !string.IsNullOrEmpty(app.RegistryPath)).ToList();
            if (targets.Count == 0)
                return;

            var name = "Uninstall keys " + this.timeProvider.GetLocalNow().ToString("yyyy-MM-dd HH-mm", System.Globalization.CultureInfo.InvariantCulture);
            if (targets.Count == 1)
                name = string.Concat(targets[0].Name.Split(Path.GetInvalidFileNameChars()));

            var file = this.dialogService.PickSaveFile(Loc.Get("Backup_Title"), name + ".reg", Loc.Get("Backup_Filter"));
            if (file is null)
                return;

            var written = false;
            if (!this.TryRun(() => written = this.appActions.ExportRegistry(file, targets.Select(app => app.App))))
                return;

            if (!written)
                this.dialogService.ShowError(Loc.Get("Backup_Title"), Loc.Get("Backup_Nothing"));
        }

        [RelayCommand]
        private void OpenTargetRegistryKey()
        {
            var app = this.GetTargets().FirstOrDefault(item => item.App.IsRegistered && !string.IsNullOrEmpty(item.RegistryPath));
            if (app is not null)
                this.TryRun(() => this.shellService.OpenRegistryKey(app.RegistryPath));
        }

        [RelayCommand]
        private void TakeOwnership(string? folder)
        {
            if (folder is null)
                return;

            if (this.dialogService.Confirm(Loc.Get("Ownership_Title"), Loc.Get("Ownership_Confirm"), Loc.Get("Ownership_Ok"), folder, true))
                this.TryRun(() => this.appActions.TakeOwnership(folder));
        }

        [RelayCommand]
        private void InvertChecks()
        {
            foreach (var app in this.AppsView.Cast<AppItemViewModel>())
                app.IsChecked = !app.IsChecked;
        }
    }
}