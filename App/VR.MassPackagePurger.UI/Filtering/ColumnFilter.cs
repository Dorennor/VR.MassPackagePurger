using System.Windows;

namespace VR.MassPackagePurger.UI.Filtering
{
    /// <summary>
    /// Excel-style value filters on grid columns: <c>IsEnabled</c> (set in XAML) shows the funnel button in the header,
    /// <c>IsActive</c> (set by <see cref="ColumnFilterPopup"/>) lights it up while some values are hidden.
    /// </summary>
    public static class ColumnFilter
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(ColumnFilter), new PropertyMetadata(false));

        public static readonly DependencyProperty IsActiveProperty =
            DependencyProperty.RegisterAttached("IsActive", typeof(bool), typeof(ColumnFilter), new PropertyMetadata(false));

        /// <summary>
        /// From a column header to its column. As text in the header's template, WPF looks the prefix up twice and throws the first time.
        /// </summary>
        public static readonly PropertyPath HeaderIsEnabledPath = new("Column.(0)", IsEnabledProperty);

        public static readonly PropertyPath HeaderIsActivePath = new("Column.(0)", IsActiveProperty);

        public static bool GetIsEnabled(DependencyObject element)
        {
            return (bool)element.GetValue(IsEnabledProperty);
        }

        public static void SetIsEnabled(DependencyObject element, bool value)
        {
            element.SetValue(IsEnabledProperty, value);
        }

        public static bool GetIsActive(DependencyObject element)
        {
            return (bool)element.GetValue(IsActiveProperty);
        }

        public static void SetIsActive(DependencyObject element, bool value)
        {
            element.SetValue(IsActiveProperty, value);
        }
    }
}