using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.UI.Main
{
    /// <summary>
    /// The app list's mouse and keyboard reactions (BCU parity): context menu, double-click, type-to-find, operations menus.
    /// </summary>
    public partial class MainWindow
    {
        private static readonly TimeSpan TypeToFindPause = TimeSpan.FromSeconds(1);

        private string typedPrefix = string.Empty;
        private DateTime lastTyped;

        private void AttachListInteraction()
        {
            var menu = (ContextMenu)this.FindResource("AppListContextMenu");
            menu.AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(this.OnOperationItemClick));
            this.AppGrid.ContextMenu = menu;
            this.AppGrid.ContextMenuOpening += this.OnListContextMenuOpening;
            this.AppGrid.MouseDoubleClick += this.OnListDoubleClick;
            this.AppGrid.PreviewTextInput += this.OnListTextInput;
            this.AttachCheckInteraction();
            this.MainMenu.AddHandler(MenuItem.ClickEvent, new RoutedEventHandler(this.OnOperationItemClick));
            this.PreviewMouseDown += this.OnWindowPreviewMouseDown;
            this.PreviewKeyDown += this.OnWindowPreviewKeyDown;
        }

        private static T? FindParent<T>(DependencyObject? element)
            where T : DependencyObject
        {
            while (element is not null and not T)
            {
                if (element is Visual)
                    element = VisualTreeHelper.GetParent(element);
                else
                    element = LogicalTreeHelper.GetParent(element);
            }

            return element as T;
        }

        /// <summary>
        /// The menu opens for the row under the mouse (or the selected row from the keyboard); nothing to act on, no menu.
        /// </summary>
        private void OnListContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            var row = FindParent<DataGridRow>(e.OriginalSource as DependencyObject);

            AppItemViewModel? item = null;
            if (row?.Item is AppItemViewModel rowItem)
            {
                item = rowItem;

                // Right-click on a row outside the selection selects it, as Explorer does.
                if (!row.IsSelected)
                {
                    this.AppGrid.SelectedItems.Clear();
                    row.IsSelected = true;
                }
            }

            this.viewModel.ContextRow = item;
            this.viewModel.RefreshMenuState();

            if (!this.viewModel.HasTargets)
                e.Handled = true;
        }

        private void OnOperationsMenuOpened(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource != sender)
                return;

            this.viewModel.ContextRow = null;
            this.viewModel.RefreshMenuState();
        }

        /// <summary>
        /// Items of the Run and Take ownership submenus are file paths, not commands.
        /// </summary>
        private void OnOperationItemClick(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not MenuItem { DataContext: string path } item)
                return;

            if (ItemsControl.ItemsControlFromItemContainer(item) is not MenuItem { Tag: string kind })
                return;

            switch (kind)
            {
                case "Run":
                    this.viewModel.RunExecutableCommand.Execute(path);
                    break;

                case "Ownership":
                    this.viewModel.TakeOwnershipCommand.Execute(path);
                    break;
            }

            e.Handled = true;
        }

        private async void OnListDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;

            // Double-clicking the checkbox itself only toggles it; headers and empty space do nothing.
            if (FindParent<ToggleButton>(source) is not null || FindParent<DataGridColumnHeader>(source) is not null)
                return;

            if (FindParent<DataGridRow>(source)?.Item is not AppItemViewModel item)
                return;

            e.Handled = true;
            this.viewModel.ContextRow = null;
            await this.viewModel.OnRowDoubleClickAsync(item);
        }

        /// <summary>
        /// Typing in the list jumps to the first shown app whose name starts with the typed text (BCU type-to-find).
        /// </summary>
        private void OnListTextInput(object sender, TextCompositionEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(e.Text) || char.IsControl(e.Text[0]))
                return;

            var now = DateTime.UtcNow;
            if (now - this.lastTyped > TypeToFindPause)
                this.typedPrefix = string.Empty;

            this.lastTyped = now;
            this.typedPrefix += e.Text;

            var match = this.viewModel.AppsView.Cast<AppItemViewModel>()
                .FirstOrDefault(app => app.Name.StartsWith(this.typedPrefix, StringComparison.CurrentCultureIgnoreCase));

            if (match is null)
                return;

            this.AppGrid.SelectedItems.Clear();
            this.AppGrid.SelectedItem = match;
            this.AppGrid.ScrollIntoView(match);
            e.Handled = true;
        }

        /// <summary>
        /// A click anywhere outside the slide-over closes it (the click still does its normal job).
        /// </summary>
        private void OnWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!this.viewModel.IsDetailsOverlayOpen || e.OriginalSource is not DependencyObject source)
                return;

            if (!IsInside(source, this.DetailsOverlay))
                this.viewModel.IsDetailsOverlayOpen = false;
        }

        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && this.viewModel.IsDetailsOverlayOpen)
            {
                this.viewModel.IsDetailsOverlayOpen = false;
                e.Handled = true;
            }
        }

        private static bool IsInside(DependencyObject element, DependencyObject container)
        {
            while (element is not null)
            {
                if (element == container)
                    return true;

                if (element is Visual or System.Windows.Media.Media3D.Visual3D)
                    element = VisualTreeHelper.GetParent(element) ?? LogicalTreeHelper.GetParent(element);
                else
                    element = LogicalTreeHelper.GetParent(element);
            }

            return false;
        }

        /// <summary>
        /// Slides the details panel in from the right (and back out).
        /// </summary>
        private void AnimateDetailsOverlay(bool open)
        {
            var duration = TimeSpan.FromMilliseconds(200);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var distance = this.DetailsOverlay.Width + 24;

            if (open)
            {
                this.DetailsOverlay.Visibility = Visibility.Visible;
                this.DetailsOverlayShift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(distance, 0, duration) { EasingFunction = ease });
                this.DetailsOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration));
                return;
            }

            var slide = new DoubleAnimation(0, distance, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            slide.Completed += (_, _) =>
            {
                if (!this.viewModel.IsDetailsOverlayOpen)
                    this.DetailsOverlay.Visibility = Visibility.Collapsed;
            };

            this.DetailsOverlayShift.BeginAnimation(TranslateTransform.XProperty, slide);
            this.DetailsOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, duration));
        }

        private void OnExitClick(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Fits every non-stretching column to its content (BCU "Auto-resize all columns").
        /// </summary>
        private void OnAutoResizeColumnsClick(object sender, RoutedEventArgs e)
        {
            foreach (var column in this.AppGrid.Columns.Where(column => column.Visibility == Visibility.Visible && !column.Width.IsStar))
            {
                column.Width = new DataGridLength(0, DataGridLengthUnitType.Auto);
                column.Width = new DataGridLength(1, DataGridLengthUnitType.Auto);
            }
        }
    }
}