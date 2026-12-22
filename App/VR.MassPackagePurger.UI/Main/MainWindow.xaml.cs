using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

using CommunityToolkit.Mvvm.Input;

using VR.MassPackagePurger.UI.Filtering;
using VR.MassPackagePurger.UI.Helpers;
using VR.MassPackagePurger.UI.Shared.Helpers;
using VR.MassPackagePurger.ViewModels.Main;
using VR.MassPackagePurger.ViewModels.Settings;

namespace VR.MassPackagePurger.UI.Main
{
    public partial class MainWindow
    {
        private const double MinPaneWidth = 160;
        private const double SplitterWidth = 12;

        private readonly MainViewModel viewModel;
        private readonly IThemeService themeService;
        private bool wasMaximizedBeforeMinimize;

        public MainWindow(MainViewModel viewModel, IThemeService themeService)
        {
            this.viewModel = viewModel;
            this.themeService = themeService;
            this.FocusSearchCommand = new RelayCommand(this.FocusSearch);
            this.DataContext = viewModel;
            this.InitializeComponent();
            HorizontalWheel.Attach(this);
            FastWheel.Attach(this.AppGrid);
            ThemedAppIcon.Attach(this, this.TitleBarIcon);

            var settings = viewModel.Settings;
            WindowPlacement.Apply(this, settings.Window);
            this.wasMaximizedBeforeMinimize = settings.Window.IsMaximized;
            this.ApplyPaneLayout();
            ColumnLayout.Apply(this.AppGrid, settings.Columns);
            this.ApplySort();
            this.AttachHeaderMenu();
            this.AttachListInteraction();
            this.AttachTreemap();
            this.AttachListView();
            this.AttachSourceSelection();
            this.AttachAdaptiveHeader();
            ColumnFilterPopup.Attach(this.AppGrid, this.viewModel);

            this.Loaded += this.OnLoaded;
            this.StateChanged += this.OnStateChanged;
            this.Closing += this.OnClosing;
            this.AppGrid.Sorting += this.OnGridSorting;
            this.AppGrid.SizeChanged += this.OnAppGridSizeChanged;
            this.viewModel.PropertyChanged += this.OnViewModelPropertyChanged;
            this.viewModel.RestartRequested += this.OnRestartRequested;
            this.viewModel.ExitRequested += (_, _) => this.Close();
            this.viewModel.Updates.InstallRequested += this.OnInstallRequested;
        }

        public ICommand FocusSearchCommand { get; }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            this.Loaded -= this.OnLoaded;
            this.ApplyTheme();
            this.viewModel.LoadStartupList(Environment.GetCommandLineArgs().Skip(1));
            var updateCheck = this.viewModel.Updates.CheckAtStartAsync();
            await (this.viewModel.ReloadCommand.ExecutionTask ?? this.viewModel.ReloadCommand.ExecuteAsync(null));
            await updateCheck;
        }

        private void OnAppGridSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ColumnLayout.Fit(this.AppGrid);
        }

        private void OnStateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState != WindowState.Minimized)
                this.wasMaximizedBeforeMinimize = this.WindowState == WindowState.Maximized;
        }

        private void OnClosing(object? sender, CancelEventArgs e)
        {
            if (!this.viewModel.ConfirmLeaveList())
            {
                e.Cancel = true;

                return;
            }

            var settings = this.viewModel.Settings;
            this.StorePaneWidths();
            settings.Columns = ColumnLayout.Capture(this.AppGrid);
            WindowPlacement.Capture(this, settings.Window, this.wasMaximizedBeforeMinimize);
            this.viewModel.SaveSettings();
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(MainViewModel.ShownCount):
                    // Rows arrived (first scan, filters): check the columns once the grid has laid them out.
                    this.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => ColumnLayout.Fit(this.AppGrid));
                    break;

                case nameof(MainViewModel.SelectedTheme):
                case nameof(MainViewModel.SelectedAccent):
                    this.ApplyTheme();
                    break;

                case nameof(MainViewModel.ShowFilterPane):
                case nameof(MainViewModel.IsDetailsDocked):
                    this.StorePaneWidths();
                    this.ApplyPaneLayout();
                    break;

                case nameof(MainViewModel.IsDetailsOverlayOpen):
                    this.AnimateDetailsOverlay(this.viewModel.IsDetailsOverlayOpen);
                    break;
            }
        }

        private void ApplyTheme()
        {
            this.themeService.Apply(this, this.viewModel.Settings.Theme, this.viewModel.Settings.Accent);
        }

        private void FocusSearch()
        {
            this.SearchBox.Focus();
            this.SearchBox.SelectAll();
        }

        /// <summary>
        /// Closing saves the settings (with the new language); the new instance inherits our elevation, so no second UAC prompt.
        /// </summary>
        private void OnRestartRequested(object? sender, EventArgs e)
        {
            this.Close();

            if (!this.IsVisible)
                StartAgain();
        }

        /// <summary>
        /// The installer replaces the files, so this window goes first. Not while a dialog is open: it may be uninstalling something.
        /// </summary>
        private void OnInstallRequested(object? sender, EventArgs e)
        {
            if (ComponentDispatcher.IsThreadModal)
                return;

            this.Close();

            if (!this.IsVisible && !this.viewModel.Updates.TryInstall())
                StartAgain();
        }

        private static void StartAgain()
        {
            if (Environment.ProcessPath is { } path)
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = false });
        }

        private void OnClearSearchClick(object sender, RoutedEventArgs e)
        {
            this.viewModel.SearchText = string.Empty;
            this.SearchBox.Focus();
        }

        private void OnListMoreClick(object sender, RoutedEventArgs e)
        {
            var menu = this.ListMoreButton.ContextMenu;
            menu.PlacementTarget = this.ListMoreButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnSourcesMoreClick(object sender, RoutedEventArgs e)
        {
            var menu = this.SourcesMoreButton.ContextMenu;
            menu.PlacementTarget = this.SourcesMoreButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnSearchOptionsClick(object sender, RoutedEventArgs e)
        {
            var menu = this.SearchOptionsButton.ContextMenu;
            menu.PlacementTarget = this.SearchOptionsButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape)
                return;

            this.viewModel.SearchText = string.Empty;
            e.Handled = true;
        }

        private void OnColumnsButtonClick(object sender, RoutedEventArgs e)
        {
            var menu = ColumnLayout.CreateChooserMenu(this.AppGrid);
            menu.PlacementTarget = this.ColumnsButton;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        /// <summary>
        /// Right-click on any column header opens the same column chooser.
        /// </summary>
        private void AttachHeaderMenu()
        {
            var baseStyle = this.AppGrid.ColumnHeaderStyle ?? this.TryFindResource(typeof(DataGridColumnHeader)) as Style;
            var style = new Style(typeof(DataGridColumnHeader), baseStyle);
            style.Setters.Add(new EventSetter(ContextMenuOpeningEvent, new ContextMenuEventHandler(this.OnHeaderContextMenuOpening)));
            style.Setters.Add(new Setter(ContextMenuProperty, new ContextMenu()));
            this.AppGrid.ColumnHeaderStyle = style;
        }

        private void OnHeaderContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            if (sender is DataGridColumnHeader header)
                header.ContextMenu = ColumnLayout.CreateChooserMenu(this.AppGrid);
        }

        private void OnGridSorting(object sender, DataGridSortingEventArgs e)
        {
            var column = e.Column;

            // The grid sets the new direction after this event; read it once it has.
            this.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                var key = ColumnLayout.GetKey(column);

                if (key is null || column.SortDirection is null)
                    return;

                this.viewModel.Settings.SortColumn = key;
                this.viewModel.Settings.SortDescending = column.SortDirection == ListSortDirection.Descending;
                this.ApplyGrouping();
            });
        }

        private void ApplySort()
        {
            var settings = this.viewModel.Settings;
            var column = this.AppGrid.Columns.FirstOrDefault(c => ColumnLayout.GetKey(c) == settings.SortColumn)
                ?? this.AppGrid.Columns.First(c => ColumnLayout.GetKey(c) == "Name");

            var direction = ListSortDirection.Ascending;

            if (settings.SortDescending)
                direction = ListSortDirection.Descending;

            var view = this.viewModel.AppsView;
            view.SortDescriptions.Clear();
            view.SortDescriptions.Add(new(column.SortMemberPath, direction));
            column.SortDirection = direction;
        }

        /// <summary>
        /// The details slide in a little and fade in when the selected app changes.
        /// </summary>
        private void OnDetailsTargetUpdated(object? sender, DataTransferEventArgs e)
        {
            if (e.Property != DataContextProperty)
                return;

            var duration = TimeSpan.FromMilliseconds(220);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            this.DetailsScroll.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));

            if (this.DetailsScroll.RenderTransform is TranslateTransform transform)
                transform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(14, 0, duration) { EasingFunction = ease });
        }

        /// <summary>
        /// A hidden pane gives its column (and its splitter's) back to the list; its width is kept for when it comes back.
        /// </summary>
        private void ApplyPaneLayout()
        {
            var window = this.viewModel.Settings.Window;
            SetPane(this.FilterColumn, this.FilterSplitterColumn, this.viewModel.ShowFilterPane, window.FilterPaneWidth);
            SetPane(this.DetailsColumn, this.DetailsSplitterColumn, this.viewModel.IsDetailsDocked, window.DetailsPaneWidth);
        }

        private void StorePaneWidths()
        {
            var window = this.viewModel.Settings.Window;

            if (this.FilterColumn.ActualWidth >= MinPaneWidth)
                window.FilterPaneWidth = this.FilterColumn.ActualWidth;

            if (this.DetailsColumn.ActualWidth >= MinPaneWidth)
                window.DetailsPaneWidth = this.DetailsColumn.ActualWidth;
        }

        private static void SetPane(ColumnDefinition pane, ColumnDefinition splitter, bool isVisible, double width)
        {
            if (!isVisible)
            {
                pane.MinWidth = 0;
                pane.Width = new GridLength(0);
                splitter.Width = new GridLength(0);

                return;
            }

            pane.MinWidth = MinPaneWidth;
            pane.Width = new GridLength(Math.Max(width, MinPaneWidth));
            splitter.Width = new GridLength(SplitterWidth);
        }
    }
}