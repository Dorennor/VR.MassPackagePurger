using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

using VR.MassPackagePurger.Models.Settings;

namespace VR.MassPackagePurger.UI.Helpers
{
    /// <summary>
    /// Saves and restores the app list columns (visibility, width, order) by header text, and builds the column chooser menu.
    /// The header-less checkbox column is fixed and never listed.
    /// </summary>
    public static class ColumnLayout
    {
        /// <summary>
        /// Stable column id for the saved layout (headers are translated, so they can't be the key).
        /// </summary>
        public static readonly DependencyProperty KeyProperty =
            DependencyProperty.RegisterAttached("Key", typeof(string), typeof(ColumnLayout), new PropertyMetadata(null));

        private static readonly HashSet<string> HiddenByDefault =
        [
            "InstallFolder", "UninstallCommand", "RegistryKey", "QuietCommand", "UninstallerKind", "Architecture", "Startup",
            "Certificate", "Integrity", "SystemComponent", "Protected", "ProductCode", "AboutUrl", "InstallSource",
            "UninstallerLocation", "ModifyCommand", "Comment", "Note", "DisplayIcon", "DateSource",
        ];

        private static readonly HashSet<string> AlwaysVisible = ["Name"];

        /// <summary>
        /// The width each column is meant to have (saved, else XAML): what a squashed column gets back.
        /// </summary>
        private static readonly ConditionalWeakTable<DataGridColumn, object> DefaultWidths = [];

        /// <summary>
        /// Narrower than any width a visible column is meant to have: such a column was squashed by the grid (it can lay
        /// out once at almost no width while the window opens and then not give the width back).
        /// </summary>
        private const double SquashedWidth = 40;

        /// <summary>
        /// Width of one star unit when star columns can't fill (Name is 2*: 320 px).
        /// </summary>
        private const double StarUnitWidth = 160;

        /// <summary>
        /// Room kept for the vertical scroll bar when checking whether all columns fit.
        /// </summary>
        private const double ScrollBarAllowance = 24;

        /// <summary>
        /// The fixed width a star column got from <see cref="Fit"/> because the columns did not fit.
        /// </summary>
        private static readonly ConditionalWeakTable<DataGridColumn, object> StandIns = [];

        public static string? GetKey(DependencyObject column)
        {
            return (string?)column.GetValue(KeyProperty);
        }

        public static void SetKey(DependencyObject column, string? value)
        {
            column.SetValue(KeyProperty, value);
        }

        public static void Apply(DataGrid grid, IReadOnlyList<ColumnSettings> saved)
        {
            var byKey = saved.Where(s => !string.IsNullOrEmpty(s.Key)).GroupBy(s => s.Key).ToDictionary(g => g.Key, g => g.First());
            var columns = grid.Columns.ToList();

            foreach (var column in columns)
            {
                var key = GetKey(column);

                if (key is null)
                    continue;

                var isVisible = !HiddenByDefault.Contains(key);

                if (byKey.TryGetValue(key, out var settings))
                {
                    isVisible = settings.IsVisible || AlwaysVisible.Contains(key);

                    if (settings.Width is > 20)
                        column.Width = new DataGridLength(settings.Width.Value);
                }

                DefaultWidths.AddOrUpdate(column, column.Width);

                column.Visibility = ToVisibility(isVisible);
            }

            // Saved order first (fixed columns keep their place at the start), unknown columns after in XAML order.
            var ordered = columns
                .Select((column, index) => (column, index))
                .OrderBy(pair => GetOrderKey(pair.column, pair.index, byKey))
                .Select(pair => pair.column)
                .ToList();

            for (var index = 0; index < ordered.Count; index++)
                ordered[index].DisplayIndex = index;
        }

        public static List<ColumnSettings> Capture(DataGrid grid)
        {
            var result = new List<ColumnSettings>();

            foreach (var column in grid.Columns)
            {
                var key = GetKey(column);

                if (key is null)
                    continue;

                result.Add(new()
                {
                    Key = key,
                    IsVisible = column.Visibility == Visibility.Visible,
                    Width = CapturedWidth(column),
                    DisplayIndex = column.DisplayIndex,
                });
            }

            return result;
        }

        /// <summary>
        /// Keeps every visible column at its intended width. While the grid has a star column it fits all columns into
        /// its width, squashing even fixed ones to a few pixels when they don't fit (many columns shown, or the first
        /// layout while the window opens) instead of scrolling. So star columns stay star only while everything fits;
        /// otherwise they get a fixed stand-in width and the grid scrolls sideways. Widths the user set are kept.
        /// </summary>
        public static void Fit(DataGrid grid)
        {
            if (grid.ActualWidth < 400)
                return;

            var visible = grid.Columns.Where(column => column.Visibility == Visibility.Visible).ToList();
            var needed = 0.0;

            foreach (var column in visible)
            {
                var intended = GetIntendedWidth(column);

                if (intended.IsStar)
                    needed += StandInWidth(intended);
                else if (intended.IsAbsolute)
                    needed += intended.Value;
                else
                    needed += column.ActualWidth;
            }

            var fits = needed <= grid.ActualWidth - ScrollBarAllowance;

            foreach (var column in visible)
            {
                // A fresh length: the column's own one carries the squashed display width along.
                var intended = GetIntendedWidth(column);
                var target = new DataGridLength(intended.Value, intended.UnitType);

                if (target.IsStar && !fits)
                {
                    target = new DataGridLength(StandInWidth(target));
                    StandIns.AddOrUpdate(column, target.Value);
                }
                else
                {
                    StandIns.Remove(column);
                }

                if (column.Width.UnitType != target.UnitType || column.Width.Value != target.Value)
                {
                    column.Width = target;
                    continue;
                }

                var squashed = column.ActualWidth < SquashedWidth;

                if (target.IsAbsolute && column.ActualWidth < target.Value - 1)
                    squashed = true;

                if (!squashed)
                    continue;

                // The same value again would be no change: go through Auto so the grid measures the column anew.
                column.Width = DataGridLength.Auto;
                column.Width = target;
            }
        }

        public static ContextMenu CreateChooserMenu(DataGrid grid)
        {
            var menu = new ContextMenu();

            foreach (var column in grid.Columns.OrderBy(c => c.DisplayIndex))
            {
                var key = GetKey(column);

                if (key is null)
                    continue;

                var item = new MenuItem
                {
                    Header = column.Header,
                    IsCheckable = true,
                    IsChecked = column.Visibility == Visibility.Visible,
                    IsEnabled = !AlwaysVisible.Contains(key),
                    StaysOpenOnClick = true,
                };

                var target = column;
                item.Click += (_, _) =>
                {
                    target.Visibility = ToVisibility(item.IsChecked);
                    Fit(grid);
                };
                menu.Items.Add(item);
            }

            return menu;
        }

        /// <summary>
        /// The width a column should have now: what it has, unless that is a stand-in for its star width (see
        /// <see cref="Fit"/>) or the grid squashed it. A width the user dragged replaces the star width for good.
        /// </summary>
        private static DataGridLength GetIntendedWidth(DataGridColumn column)
        {
            DefaultWidths.TryGetValue(column, out var boxed);
            var original = column.Width;

            if (boxed is DataGridLength saved)
                original = saved;

            if (original.IsStar && StandIns.TryGetValue(column, out var standIn) && column.Width.IsAbsolute && column.Width.Value != (double)standIn)
            {
                // Resized by the user while it had the stand-in width.
                StandIns.Remove(column);
                DefaultWidths.AddOrUpdate(column, column.Width);

                return column.Width;
            }

            if (original.IsStar)
                return original;

            // Fixed or auto-sized ("Auto-resize all columns"): as it is.
            return column.Width;
        }

        private static double StandInWidth(DataGridLength star)
        {
            return StarUnitWidth * star.Value;
        }

        private static bool IsStandIn(DataGridColumn column)
        {
            return StandIns.TryGetValue(column, out var standIn) && column.Width.IsAbsolute && column.Width.Value == (double)standIn;
        }

        /// <summary>
        /// A squashed width is not saved, nor a star width or its stand-in (see <see cref="Fit"/>): the column gets its
        /// XAML width next time.
        /// </summary>
        private static double? CapturedWidth(DataGridColumn column)
        {
            if (column.ActualWidth < SquashedWidth || column.Width.IsStar || IsStandIn(column))
                return null;

            return column.ActualWidth;
        }

        private static (int Group, int Index) GetOrderKey(DataGridColumn column, int xamlIndex, Dictionary<string, ColumnSettings> byKey)
        {
            var key = GetKey(column);

            if (key is null)
                return (0, xamlIndex);

            if (byKey.TryGetValue(key, out var settings) && settings.DisplayIndex is { } displayIndex)
                return (1, displayIndex);

            return (2, xamlIndex);
        }

        private static Visibility ToVisibility(bool isVisible)
        {
            if (isVisible)
                return Visibility.Visible;

            return Visibility.Collapsed;
        }
    }
}