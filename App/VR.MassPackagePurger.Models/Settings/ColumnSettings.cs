namespace VR.MassPackagePurger.Models.Settings
{
    /// <summary>
    /// Saved layout of one app list column; <see cref="Key"/> is the column's stable id.
    /// </summary>
    public class ColumnSettings
    {
        public string Key { get; set; } = string.Empty;

        public bool IsVisible { get; set; } = true;

        public double? Width { get; set; }

        public int? DisplayIndex { get; set; }
    }
}