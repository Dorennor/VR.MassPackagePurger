using System.Windows.Controls.Primitives;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.UI.Main
{
    /// <summary>
    /// BCU treemap: a click selects the app in the list, a right-click opens the list's menu for it.
    /// </summary>
    public partial class MainWindow
    {
        private void AttachTreemap()
        {
            this.AppTreemap.TileClicked += (_, app) => this.SelectFromTreemap(app);
            this.AppTreemap.TileContextRequested += (_, app) => this.OpenTreemapMenu(app);
        }

        private void SelectFromTreemap(AppItemViewModel app)
        {
            this.AppGrid.SelectedItems.Clear();
            this.AppGrid.SelectedItem = app;
            this.AppGrid.ScrollIntoView(app);
        }

        private void OpenTreemapMenu(AppItemViewModel app)
        {
            this.SelectFromTreemap(app);
            this.viewModel.ContextRow = app;
            this.viewModel.RefreshMenuState();

            if (!this.viewModel.HasTargets || this.AppGrid.ContextMenu is not { } menu)
                return;

            menu.PlacementTarget = this.AppTreemap;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
        }

        private void OnTreemapResize(object sender, DragDeltaEventArgs e)
        {
            this.viewModel.TreemapHeight -= e.VerticalChange;
        }
    }
}