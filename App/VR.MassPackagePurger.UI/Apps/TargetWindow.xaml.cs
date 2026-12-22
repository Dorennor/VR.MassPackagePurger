using System.Windows;
using System.Windows.Input;

using Microsoft.Win32;

using VR.MassPackagePurger.ViewModels;

namespace VR.MassPackagePurger.UI.Apps
{
    /// <summary>
    /// BCU "Uninstall by window, shortcut or file": the user points at a program and gets its folder.
    /// </summary>
    public partial class TargetWindow
    {
        private bool isDragging;

        public TargetWindow()
        {
            this.InitializeComponent();
        }

        /// <summary>
        /// Picked windows, files, shortcuts or folders; empty when cancelled.
        /// </summary>
        public IReadOnlyList<string> Paths { get; private set; } = [];

        private void Finish(IReadOnlyList<string> paths)
        {
            if (paths.Count == 0)
                return;

            this.Paths = paths;
            this.DialogResult = true;
        }

        /// <summary>
        /// The main window hides while aiming so the windows behind it can be reached, as in BCU.
        /// </summary>
        private void OnCrosshairDown(object sender, MouseButtonEventArgs e)
        {
            this.isDragging = this.Crosshair.CaptureMouse();

            if (this.isDragging)
                this.Owner?.Hide();
        }

        private void OnCrosshairMove(object sender, MouseEventArgs e)
        {
            if (!this.isDragging)
                return;

            if (WindowTargeting.GetProcessUnderCursor() is { } target)
                this.HoverText.Text = target.Name + " — " + target.Path;
            else
                this.HoverText.Text = Loc.Get("Target_DragHint");
        }

        private void OnCrosshairUp(object sender, MouseButtonEventArgs e)
        {
            if (!this.isDragging)
                return;

            this.isDragging = false;
            this.Crosshair.ReleaseMouseCapture();
            var target = WindowTargeting.GetProcessUnderCursor();
            this.Owner?.Show();
            this.Activate();

            if (target is not null)
                this.Finish([target.Path]);
        }

        private void OnPickFileClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = Loc.Get("Target_PickFile"),
                Filter = Loc.Get("Target_FileFilter"),
                Multiselect = true,
                DereferenceLinks = false,
            };

            if (dialog.ShowDialog(this) == true)
                this.Finish(dialog.FileNames);
        }

        private void OnPickFolderClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog { Title = Loc.Get("Target_PickFolder"), Multiselect = true };

            if (dialog.ShowDialog(this) == true)
                this.Finish(dialog.FolderNames);
        }

        private void OnDragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Link;
            else
                e.Effects = DragDropEffects.None;

            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
                this.Finish(paths);
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}