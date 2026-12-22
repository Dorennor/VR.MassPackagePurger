using CommunityToolkit.Mvvm.Input;

namespace VR.MassPackagePurger.ViewModels.Uninstall
{
    /// <summary>
    /// BCU confirmation list order: drag a row by its handle, or right-click → move up / down / to top / to bottom.
    /// Uninstallers run in this order.
    /// </summary>
    public partial class UninstallViewModel
    {
        /// <summary>
        /// Moves <paramref name="row"/> to the place of <paramref name="target"/> (drag and drop).
        /// </summary>
        public void MoveRow(UninstallRowViewModel row, UninstallRowViewModel target)
        {
            this.MoveRowTo(row, this.Rows.IndexOf(target));
        }

        [RelayCommand]
        private void MoveRowUp(UninstallRowViewModel? row)
        {
            if (row is not null)
                this.MoveRowTo(row, this.Rows.IndexOf(row) - 1);
        }

        [RelayCommand]
        private void MoveRowDown(UninstallRowViewModel? row)
        {
            if (row is not null)
                this.MoveRowTo(row, this.Rows.IndexOf(row) + 1);
        }

        [RelayCommand]
        private void MoveRowToTop(UninstallRowViewModel? row)
        {
            if (row is not null)
                this.MoveRowTo(row, 0);
        }

        [RelayCommand]
        private void MoveRowToBottom(UninstallRowViewModel? row)
        {
            if (row is not null)
                this.MoveRowTo(row, this.Rows.Count - 1);
        }

        private void MoveRowTo(UninstallRowViewModel row, int index)
        {
            var current = this.Rows.IndexOf(row);

            if (!this.IsConfirmStep || current < 0 || index < 0 || index >= this.Rows.Count || index == current)
                return;

            this.Rows.Move(current, index);
        }
    }
}