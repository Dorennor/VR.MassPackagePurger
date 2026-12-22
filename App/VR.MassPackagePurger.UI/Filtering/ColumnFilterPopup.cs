using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

using VR.MassPackagePurger.ViewModels.Filtering;

namespace VR.MassPackagePurger.UI.Filtering
{
    /// <summary>
    /// Opens a column's value filter from the funnel button in its header and keeps the funnels lit while filters hide
    /// values. Works for any grid whose DataContext is an <see cref="IColumnFilterSource"/>.
    /// </summary>
    public static class ColumnFilterPopup
    {
        /// <summary>
        /// The header template's funnel button carries this tag.
        /// </summary>
        public const string ButtonTag = "ColumnFilter";

        public static void Attach(DataGrid grid, IColumnFilterSource source)
        {
            grid.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) => OnClick(grid, source, e)));
            source.ColumnFiltersChanged += (_, _) => UpdateIndicators(grid, source);
            UpdateIndicators(grid, source);
        }

        private static void OnClick(DataGrid grid, IColumnFilterSource source, RoutedEventArgs e)
        {
            if (e.OriginalSource is not Button { Tag: ButtonTag } button)
                return;

            e.Handled = true;

            if (FindHeader(button)?.Column is not { } column || string.IsNullOrEmpty(column.SortMemberPath))
                return;

            var title = Convert.ToString(column.Header, System.Globalization.CultureInfo.CurrentCulture) ?? string.Empty;
            var filter = new ColumnFilterViewModel(source, column.SortMemberPath, title);
            var panel = new ColumnFilterPanel { DataContext = filter, Width = GetPanelWidth(filter) };

            // Columns in the right half open the panel leftwards from the funnel, so it stays inside the window; the rest
            // open to the right (Windows still moves a popup back on screen if needed).
            var offset = 0.0;

            if (Window.GetWindow(button) is { } window && button.TranslatePoint(default, window).X > window.ActualWidth / 2)
                offset = button.ActualWidth - panel.Width;

            var popup = new Popup
            {
                PlacementTarget = button,
                Placement = PlacementMode.Bottom,
                HorizontalOffset = offset,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = panel,
            };

            // Keys go to the panel (search box first), so Esc closes it.
            panel.PreviewKeyDown += (_, args) =>
            {
                if (args.Key == Key.Escape)
                {
                    popup.IsOpen = false;
                    args.Handled = true;
                }
            };
            popup.Opened += (_, _) => panel.FocusFirst();
            popup.IsOpen = true;
            UpdateIndicators(grid, source);
        }

        /// <summary>
        /// Wide enough for the longest value (folder paths), within 280..480.
        /// </summary>
        private static double GetPanelWidth(ColumnFilterViewModel filter)
        {
            var longest = filter.Values.Select(value => value.Text.Length).DefaultIfEmpty(0).Max();

            return Math.Clamp(110 + (longest * 7.2), 280, 480);
        }

        private static void UpdateIndicators(DataGrid grid, IColumnFilterSource source)
        {
            foreach (var column in grid.Columns)
            {
                if (ColumnFilter.GetIsEnabled(column))
                    ColumnFilter.SetIsActive(column, source.ColumnFilters.IsActive(column.SortMemberPath));
            }
        }

        private static DataGridColumnHeader? FindHeader(DependencyObject? element)
        {
            while (element is not null and not DataGridColumnHeader)
                element = VisualTreeHelper.GetParent(element);

            return element as DataGridColumnHeader;
        }
    }
}