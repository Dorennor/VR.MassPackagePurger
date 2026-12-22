using System.Windows;
using System.Windows.Input;

using VR.MassPackagePurger.ViewModels.Uninstall;

namespace VR.MassPackagePurger.UI.Uninstall
{
    /// <summary>
    /// BCU confirmation list: drag a row by its handle onto another row to put it there.
    /// </summary>
    public partial class UninstallWindow
    {
        private void OnDragHandleDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement { DataContext: UninstallRowViewModel row } handle)
                return;

            e.Handled = true;
            DragDrop.DoDragDrop(handle, new DataObject(typeof(UninstallRowViewModel), row), DragDropEffects.Move);
        }

        private void OnConfirmDragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.None;

            if (e.Data.GetDataPresent(typeof(UninstallRowViewModel)))
                e.Effects = DragDropEffects.Move;

            e.Handled = true;
        }

        private void OnConfirmDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(typeof(UninstallRowViewModel)) is not UninstallRowViewModel row
                || (e.OriginalSource as FrameworkElement)?.DataContext is not UninstallRowViewModel target)
            {
                return;
            }

            this.viewModel.MoveRow(row, target);
            e.Handled = true;
        }
    }
}