using System.Collections.ObjectModel;
using System.IO;
using System.Text;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.Interfaces.Apps;
using VR.MassPackagePurger.Models.Properties;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// BCU's Properties window: every property of one or more apps in tabs (Overview, Uninstaller file, Registry,
    /// Certificate, Autostart), read fresh when an app is picked.
    /// </summary>
    public partial class PropertiesViewModel : ObservableObject
    {
        private readonly IAppPropertiesReader reader;
        private readonly IShellService shellService;
        private readonly IDialogService dialogService;
        private int loadNumber;

        [ObservableProperty]
        private AppItemViewModel? selectedApp;

        [ObservableProperty]
        private PropertyTabViewModel? selectedTab;

        [ObservableProperty]
        private bool isLoading;

        public PropertiesViewModel(IAppPropertiesReader reader, IShellService shellService, IDialogService dialogService)
        {
            this.reader = reader;
            this.shellService = shellService;
            this.dialogService = dialogService;
        }

        public ObservableCollection<AppItemViewModel> Apps { get; } = [];

        public ObservableCollection<PropertyTabViewModel> Tabs { get; } = [];

        public bool HasSeveralApps => this.Apps.Count > 1;

        public void Load(IEnumerable<AppItemViewModel> apps)
        {
            foreach (var app in apps.OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase))
                this.Apps.Add(app);

            this.OnPropertyChanged(nameof(this.HasSeveralApps));
            this.SelectedApp = this.Apps.FirstOrDefault();
        }

        partial void OnSelectedAppChanged(AppItemViewModel? value)
        {
            _ = this.LoadTabsAsync(value);
        }

        private async Task LoadTabsAsync(AppItemViewModel? app)
        {
            var load = ++this.loadNumber;
            var keepKey = this.SelectedTab?.Key ?? nameof(PropertyPage.Overview);

            if (app is null)
            {
                this.Tabs.Clear();
                return;
            }

            this.IsLoading = true;
            var tabs = await Task.Run(() => BuildTabs(this.reader, app));

            if (load != this.loadNumber)
                return;

            this.Tabs.Clear();
            foreach (var tab in tabs)
                this.Tabs.Add(tab);

            this.SelectedTab = this.Tabs.FirstOrDefault(tab => tab.Key == keepKey) ?? this.Tabs.FirstOrDefault();
            this.IsLoading = false;
        }

        private static List<PropertyTabViewModel> BuildTabs(IAppPropertiesReader reader, AppItemViewModel app)
        {
            var tabs = new List<PropertyTabViewModel>
            {
                CreateTab(reader, app, PropertyPage.Overview, "Prop_TabOverview"),
                CreateTab(reader, app, PropertyPage.Uninstaller, "Prop_TabUninstaller"),
                CreateTab(reader, app, PropertyPage.Registry, "Prop_TabRegistry"),
                CreateTab(reader, app, PropertyPage.Certificate, "Prop_TabCertificate"),
            };

            var autostart = app.AutostartItems
                .Select(item => new PropertyRow($"{item.Name} · {item.StateText}", $"{item.Location}: {item.Command}"))
                .ToList();

            var message = string.Empty;
            if (autostart.Count == 0)
                message = Loc.Get("Prop_NoAutostart");

            // Built from the scan result, not read by the core.
            tabs.Add(new("Autostart", Loc.Get("Prop_TabAutostart"), autostart, message));

            return tabs;
        }

        private static PropertyTabViewModel CreateTab(IAppPropertiesReader reader, AppItemViewModel app, PropertyPage page, string titleKey)
        {
            var result = reader.Read(app.App, page);
            var rows = result.Rows;

            if (page == PropertyPage.Certificate)
                rows = [.. rows.Select(row => row with { Name = Loc.Get("CertProp_" + row.Name) })];

            return new(page.ToString(), Loc.Get(titleKey), rows, GetMessage(result));
        }

        private static string GetMessage(PropertyPageResult result)
        {
            switch (result.Problem)
            {
                case PropertyPageProblem.None:
                    return string.Empty;

                case PropertyPageProblem.Failed:
                    return Loc.Format("Prop_Failed", result.Detail);

                case PropertyPageProblem.UninstallerMissing:
                    return Loc.Format("Prop_UninstallerMissing", result.Detail);

                default:
                    return Loc.Get("Prop_" + result.Problem);
            }
        }

        private string GetTabText()
        {
            var builder = new StringBuilder();
            if (this.SelectedTab is not { } tab)
                return string.Empty;

            foreach (var row in tab.Rows)
                builder.Append(row.Name).Append('\t').AppendLine(row.Value);

            return builder.ToString();
        }

        [RelayCommand]
        private void CopyTab()
        {
            this.shellService.CopyText(this.GetTabText());
        }

        [RelayCommand]
        private void SaveTab()
        {
            if (this.SelectedApp is not { } app || this.SelectedTab is not { } tab)
                return;

            var name = string.Concat($"{app.Name} - {tab.Title}".Split(Path.GetInvalidFileNameChars()));
            var file = this.dialogService.PickSaveFile(Loc.Get("Prop_SaveTitle"), name + ".txt", Loc.Get("Prop_SaveFilter"));
            if (file is null)
                return;

            try
            {
                File.WriteAllText(file, this.GetTabText());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                this.dialogService.ShowError(Loc.Get("Prop_SaveTitle"), ex.Message);
            }
        }

        [RelayCommand]
        private void CopyRow(PropertyRow? row)
        {
            if (row is not null)
                this.shellService.CopyText(row.Value);
        }
    }
}