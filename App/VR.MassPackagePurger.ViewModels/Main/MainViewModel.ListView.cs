using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// BCU "List view settings" (side pane and Settings → Interface): check boxes, groups, highlight colors.
    /// </summary>
    public partial class MainViewModel
    {
        [ObservableProperty]
        private bool useCheckboxes = true;

        [ObservableProperty]
        private bool showGroups;

        [ObservableProperty]
        private bool highlightCertified;

        [ObservableProperty]
        private bool highlightMissing = true;

        [ObservableProperty]
        private bool highlightSpecial;

        [ObservableProperty]
        private bool colorBlindMode;

        /// <summary>
        /// Rows selected in the grid (set by the window); the targets of operations when check boxes are off.
        /// </summary>
        public IReadOnlyList<AppItemViewModel> SelectedRows { get; private set; } = [];

        /// <summary>
        /// The grid's selected rows (the targets while check boxes are off).
        /// </summary>
        public void SetSelectedRows(IReadOnlyList<AppItemViewModel> rows)
        {
            this.SelectedRows = rows;
            this.RefreshTargetState();
        }

        private void RestoreListView()
        {
            var settings = this.Settings.Interface;
            this.UseCheckboxes = settings.UseCheckboxes;
            this.ShowGroups = settings.ShowGroups;
            this.HighlightCertified = settings.HighlightCertified;
            this.HighlightMissing = settings.HighlightMissing;
            this.HighlightSpecial = settings.HighlightSpecial;
            this.ColorBlindMode = settings.ColorBlindMode;
            this.UpdateHighlights();
        }

        private void UpdateHighlights()
        {
            foreach (var app in this.Apps)
                app.UpdateHighlight(this.Settings.Interface);
        }

        partial void OnUseCheckboxesChanged(bool value)
        {
            this.Settings.Interface.UseCheckboxes = value;

            // Without check boxes the selection is what operations act on; hidden checks would only confuse.
            if (!value)
            {
                foreach (var app in this.Apps)
                    app.IsChecked = false;
            }
        }

        partial void OnShowGroupsChanged(bool value)
        {
            this.Settings.Interface.ShowGroups = value;
        }

        partial void OnHighlightCertifiedChanged(bool value)
        {
            this.Settings.Interface.HighlightCertified = value;
            this.UpdateHighlights();
        }

        partial void OnHighlightMissingChanged(bool value)
        {
            this.Settings.Interface.HighlightMissing = value;
            this.UpdateHighlights();
        }

        partial void OnHighlightSpecialChanged(bool value)
        {
            this.Settings.Interface.HighlightSpecial = value;
            this.UpdateHighlights();
        }

        partial void OnColorBlindModeChanged(bool value)
        {
            this.Settings.Interface.ColorBlindMode = value;
        }
    }
}