using System.Windows;
using System.Windows.Input;

using VR.MassPackagePurger.ViewModels.Main;

namespace VR.MassPackagePurger.UI.Main
{
    /// <summary>
    /// Several sources at once in the filter pane, the same way as rows in the list: Ctrl + click picks or unpicks a source,
    /// Shift + click picks a range, a plain click on a picked source checks or unchecks all picked ones.
    /// </summary>
    public partial class MainWindow
    {
        private SourceFilterViewModel? sourceAnchor;

        private void AttachSourceSelection()
        {
            this.SourceList.PreviewMouseLeftButtonDown += this.OnSourceMouseDown;
        }

        private void OnSourceMouseDown(object sender, MouseButtonEventArgs e)
        {
            if ((e.OriginalSource as FrameworkElement)?.DataContext is not SourceFilterViewModel filter)
                return;

            var filters = this.viewModel.SourceFilters;
            var modifiers = Keyboard.Modifiers;

            if (modifiers.HasFlag(ModifierKeys.Shift) && this.sourceAnchor is { } anchor)
            {
                var from = filters.IndexOf(anchor);
                var to = filters.IndexOf(filter);

                for (var i = 0; i < filters.Count; i++)
                {
                    var inRange = i >= Math.Min(from, to) && i <= Math.Max(from, to);
                    filters[i].IsSelected = inRange && filters[i].Count > 0;
                }

                e.Handled = true;

                return;
            }

            if (modifiers.HasFlag(ModifierKeys.Control) || modifiers.HasFlag(ModifierKeys.Shift))
            {
                filter.IsSelected = !filter.IsSelected;
                this.sourceAnchor = filter;
                e.Handled = true;

                return;
            }

            var picked = filters.Where(item => item.IsSelected).ToList();

            if (filter.IsSelected && picked.Count > 1)
            {
                this.viewModel.SetSourcesChecked(picked, !filter.IsChecked);
                e.Handled = true;

                return;
            }

            // A plain click elsewhere: back to single-source behaviour (the check box toggles itself).
            foreach (var item in picked)
                item.IsSelected = false;

            this.sourceAnchor = filter;
        }
    }
}