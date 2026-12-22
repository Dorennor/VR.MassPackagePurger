using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.UI.Main
{
    /// <summary>
    /// BCU parity for check boxes with a multi-row selection (Ctrl / Shift + click): clicking the check box of a selected
    /// row, or pressing Space, checks or unchecks every selected row and keeps the selection.
    /// </summary>
    public partial class MainWindow
    {
        private void AttachCheckInteraction()
        {
            this.AppGrid.PreviewMouseLeftButtonDown += this.OnListCheckMouseDown;
            this.AppGrid.PreviewKeyDown += this.OnListCheckKeyDown;
        }

        private void OnListCheckMouseDown(object sender, MouseButtonEventArgs e)
        {
            // Ctrl / Shift clicks keep changing the selection, as everywhere in Windows.
            if (Keyboard.Modifiers != ModifierKeys.None)
                return;

            var source = e.OriginalSource as DependencyObject;

            if (FindParent<ToggleButton>(source) is null || FindParent<DataGridRow>(source)?.Item is not AppItemViewModel row)
                return;

            var selected = this.SelectedRows();

            // A single row, or a row outside the selection: the normal click (select it, toggle its box).
            if (selected.Count < 2 || !selected.Contains(row))
                return;

            SetChecked(selected, !row.IsChecked);
            e.Handled = true;
        }

        private void OnListCheckKeyDown(object sender, KeyEventArgs e)
        {
            // A space right after typed letters belongs to type-to-find ("Age of…").
            if (e.Key != Key.Space || Keyboard.Modifiers != ModifierKeys.None || DateTime.Now - this.lastTyped < TypeToFindPause)
                return;

            // The focused check box handles Space itself; only the row's own keys are taken over here.
            if (e.OriginalSource is ToggleButton)
                return;

            var selected = this.SelectedRows();

            if (selected.Count == 0)
                return;

            // Mixed selection becomes all checked, as in BCU; all checked becomes unchecked.
            SetChecked(selected, !selected.All(row => row.IsChecked));
            e.Handled = true;
        }

        private List<AppItemViewModel> SelectedRows()
        {
            return [.. this.AppGrid.SelectedItems.OfType<AppItemViewModel>()];
        }

        private static void SetChecked(IEnumerable<AppItemViewModel> rows, bool value)
        {
            foreach (var row in rows)
                row.IsChecked = value;
        }
    }
}