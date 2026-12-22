using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VR.MassPackagePurger.UI.Main
{
    /// <summary>
    /// The header adapts to the window width: when the stats and the full toolbar no longer fit side by side, the toolbar
    /// buttons drop their labels (the tooltips still name them).
    /// </summary>
    public partial class MainWindow
    {
        private double fullToolbarWidth;
        private bool isToolbarCompact;

        private void AttachAdaptiveHeader()
        {
            this.HeaderBar.SizeChanged += (_, _) => this.UpdateToolbarLabels();
            this.HeaderStats.SizeChanged += (_, _) => this.UpdateToolbarLabels();
        }

        private void UpdateToolbarLabels()
        {
            // Remember how wide the toolbar is with labels, to know when they fit again.
            if (!this.isToolbarCompact)
                this.fullToolbarWidth = this.HeaderToolbar.ActualWidth;

            var compact = this.HeaderBar.ActualWidth < this.HeaderStats.DesiredSize.Width + this.fullToolbarWidth + 24;

            if (compact == this.isToolbarCompact)
                return;

            this.isToolbarCompact = compact;
            var visibility = Visibility.Visible;

            if (compact)
                visibility = Visibility.Collapsed;

            foreach (var label in FindLabels(this.HeaderToolbar))
                label.Visibility = visibility;
        }

        private static IEnumerable<TextBlock> FindLabels(DependencyObject parent)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is TextBlock { Text.Length: > 0 } label && label.Parent is StackPanel)
                    yield return label;

                foreach (var nested in FindLabels(child))
                    yield return nested;
            }
        }
    }
}