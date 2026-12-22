using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

using VR.MassPackagePurger.Services.Apps;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.UI.Apps
{
    /// <summary>
    /// BCU "Show treemap": the shown apps as tiles sized by disk space, coloured by source. Hover names the app, a click
    /// selects it in the list, a right-click asks for the app's menu.
    /// </summary>
    public class Treemap : FrameworkElement
    {
        public static readonly DependencyProperty ItemsProperty =
            DependencyProperty.Register(nameof(Items), typeof(IEnumerable), typeof(Treemap),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnItemsChanged));

        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.Register(nameof(SelectedItem), typeof(AppItemViewModel), typeof(Treemap),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        private const double Gap = 1.5;
        private const double MinLabelWidth = 54;
        private const double MinLabelHeight = 22;
        private const double LabelMargin = 3;

        private readonly List<(AppItemViewModel App, Rect Bounds)> tiles = [];
        private List<AppItemViewModel> apps = [];
        private AppItemViewModel? hovered;
        private Size laidOutFor;

        public Treemap()
        {
            this.ClipToBounds = true;
            this.ToolTip = string.Empty;
            this.SetValue(System.Windows.Controls.ToolTipService.InitialShowDelayProperty, 150);
        }

        /// <summary>
        /// Raised on a click on a tile.
        /// </summary>
        public event EventHandler<AppItemViewModel>? TileClicked;

        /// <summary>
        /// Raised on a right-click on a tile (the app's context menu).
        /// </summary>
        public event EventHandler<AppItemViewModel>? TileContextRequested;

        public IEnumerable? Items
        {
            get => (IEnumerable?)this.GetValue(ItemsProperty);
            set => this.SetValue(ItemsProperty, value);
        }

        public AppItemViewModel? SelectedItem
        {
            get => (AppItemViewModel?)this.GetValue(SelectedItemProperty);
            set => this.SetValue(SelectedItemProperty, value);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var size = new Size(this.ActualWidth, this.ActualHeight);
            drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(size));

            if (this.laidOutFor != size)
                this.Layout(size);

            var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var textBrush = (Brush)this.FindResource("TextFillColorPrimaryBrush");
            var accent = (Brush)this.FindResource("AccentTextFillColorPrimaryBrush");
            var outline = new Pen(accent, 2);

            foreach (var (app, bounds) in this.tiles)
            {
                var fill = app.SourceBrush.Clone();
                fill.Opacity = 0.35;

                if (app == this.hovered)
                    fill.Opacity = 0.55;

                drawingContext.DrawRoundedRectangle(fill, null, bounds, 3, 3);

                if (app == this.SelectedItem)
                    drawingContext.DrawRoundedRectangle(null, outline, Rect.Inflate(bounds, -1, -1), 3, 3);

                if (bounds.Width < MinLabelWidth || bounds.Height < MinLabelHeight)
                    continue;

                this.DrawLabel(drawingContext, app, bounds, textBrush, dpi);
            }
        }

        /// <summary>
        /// The name gives way to the size: a long one is cut, so the size always shows where two lines fit.
        /// </summary>
        private void DrawLabel(DrawingContext drawingContext, AppItemViewModel app, Rect bounds, Brush brush, double dpi)
        {
            var width = bounds.Width - 10;
            var size = this.CreateText(app.SizeText, width, 1, brush, dpi);
            var lines = (int)((bounds.Height - (2 * LabelMargin)) / size.Height);
            var name = this.CreateText(app.Name, width, Math.Max(1, lines - 1), brush, dpi);
            var position = new Point(bounds.X + 5, bounds.Y + LabelMargin);
            drawingContext.DrawText(name, position);

            if (lines > 1)
                drawingContext.DrawText(size, new Point(position.X, position.Y + name.Height));
        }

        private FormattedText CreateText(string text, double width, int lines, Brush brush, double dpi)
        {
            return new FormattedText(text, CultureInfo.CurrentCulture, this.FlowDirection, new Typeface("Segoe UI"), 11.5, brush, dpi)
            {
                MaxTextWidth = width,
                MaxLineCount = lines,
                Trimming = TextTrimming.CharacterEllipsis,
            };
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            this.InvalidateVisual();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var app = this.HitTest(e.GetPosition(this));

            if (app == this.hovered)
                return;

            this.hovered = app;
            this.ToolTip = Describe(app);
            this.InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            this.hovered = null;
            this.InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);

            if (this.HitTest(e.GetPosition(this)) is { } app)
                this.TileClicked?.Invoke(this, app);
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseRightButtonUp(e);

            if (this.HitTest(e.GetPosition(this)) is not { } app)
                return;

            e.Handled = true;
            this.TileContextRequested?.Invoke(this, app);
        }

        private static void OnItemsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            var treemap = (Treemap)sender;
            treemap.apps = [.. (e.NewValue as IEnumerable)?.OfType<AppItemViewModel>() ?? []];
            treemap.laidOutFor = Size.Empty;
        }

        private static string Describe(AppItemViewModel? app)
        {
            if (app is null)
                return string.Empty;

            return app.Name + Environment.NewLine + app.SizeText + " · " + app.SourceName;
        }

        private void Layout(Size size)
        {
            this.tiles.Clear();
            this.laidOutFor = size;
            var values = this.apps.Select(app => (double)(app.App.SizeBytes ?? 0)).ToList();

            foreach (var tile in TreemapLayout.Compute(values, size.Width, size.Height))
            {
                var bounds = new Rect(tile.X, tile.Y, tile.Width, tile.Height);
                bounds.Inflate(-Gap / 2, -Gap / 2);

                if (bounds.Width > 0 && bounds.Height > 0)
                    this.tiles.Add((this.apps[tile.Index], bounds));
            }
        }

        private AppItemViewModel? HitTest(Point point)
        {
            foreach (var (app, bounds) in this.tiles)
            {
                if (bounds.Contains(point))
                    return app;
            }

            return null;
        }
    }
}