using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace VR.MassPackagePurger.UI.Filtering
{
    /// <summary>
    /// Two-thumb slider: <see cref="LowerValue"/> and <see cref="UpperValue"/> between <see cref="Minimum"/> and
    /// <see cref="Maximum"/>. The template (App.xaml) stacks two thumb-only sliders over one track; the thumbs can't cross.
    /// </summary>
    [TemplatePart(Name = LowerPartName, Type = typeof(Slider))]
    [TemplatePart(Name = UpperPartName, Type = typeof(Slider))]
    [TemplatePart(Name = SelectionPartName, Type = typeof(FrameworkElement))]
    public class RangeSlider : Control
    {
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            nameof(Minimum), typeof(double), typeof(RangeSlider), new PropertyMetadata(0.0, OnLayoutChanged));

        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            nameof(Maximum), typeof(double), typeof(RangeSlider), new PropertyMetadata(100.0, OnLayoutChanged));

        public static readonly DependencyProperty LowerValueProperty = DependencyProperty.Register(
            nameof(LowerValue), typeof(double), typeof(RangeSlider),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLayoutChanged, CoerceLower));

        public static readonly DependencyProperty UpperValueProperty = DependencyProperty.Register(
            nameof(UpperValue), typeof(double), typeof(RangeSlider),
            new FrameworkPropertyMetadata(100.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLayoutChanged, CoerceUpper));

        private const string LowerPartName = "PART_Lower";
        private const string UpperPartName = "PART_Upper";
        private const string SelectionPartName = "PART_Selection";
        private const double ThumbSize = 16;

        private FrameworkElement? selection;

        static RangeSlider()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RangeSlider), new FrameworkPropertyMetadata(typeof(RangeSlider)));
        }

        public RangeSlider()
        {
            this.SizeChanged += (_, _) => this.UpdateSelection();
        }

        public double Minimum
        {
            get => (double)this.GetValue(MinimumProperty);
            set => this.SetValue(MinimumProperty, value);
        }

        public double Maximum
        {
            get => (double)this.GetValue(MaximumProperty);
            set => this.SetValue(MaximumProperty, value);
        }

        public double LowerValue
        {
            get => (double)this.GetValue(LowerValueProperty);
            set => this.SetValue(LowerValueProperty, value);
        }

        public double UpperValue
        {
            get => (double)this.GetValue(UpperValueProperty);
            set => this.SetValue(UpperValueProperty, value);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            this.selection = this.GetTemplateChild(SelectionPartName) as FrameworkElement;

            // The upper slider sits on top; whichever thumb is grabbed comes to the front so neither gets stuck under the other.
            if (this.GetTemplateChild(LowerPartName) is Slider lower && this.GetTemplateChild(UpperPartName) is Slider upper)
            {
                lower.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => SetFront(lower, upper)));
                upper.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) => SetFront(upper, lower)));
            }

            this.UpdateSelection();
        }

        private static void SetFront(UIElement front, UIElement back)
        {
            Panel.SetZIndex(front, 1);
            Panel.SetZIndex(back, 0);
        }

        private static object CoerceLower(DependencyObject d, object value)
        {
            var slider = (RangeSlider)d;

            return Math.Clamp((double)value, slider.Minimum, Math.Max(slider.Minimum, slider.UpperValue));
        }

        private static object CoerceUpper(DependencyObject d, object value)
        {
            var slider = (RangeSlider)d;

            return Math.Clamp((double)value, Math.Min(slider.Maximum, slider.LowerValue), slider.Maximum);
        }

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var slider = (RangeSlider)d;
            slider.CoerceValue(LowerValueProperty);
            slider.CoerceValue(UpperValueProperty);
            slider.UpdateSelection();
        }

        /// <summary>
        /// The accent segment between the thumbs.
        /// </summary>
        private void UpdateSelection()
        {
            if (this.selection is null)
                return;

            var range = this.Maximum - this.Minimum;
            var width = this.ActualWidth - ThumbSize;

            if (range <= 0 || width <= 0)
                return;

            var left = (this.LowerValue - this.Minimum) / range * width + (ThumbSize / 2);
            var right = (this.UpperValue - this.Minimum) / range * width + (ThumbSize / 2);
            this.selection.Margin = new Thickness(left, 0, 0, 0);
            this.selection.Width = Math.Max(0, right - left);
        }
    }
}