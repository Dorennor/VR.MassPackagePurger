using System.ComponentModel;
using System.Globalization;

using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.UI.Apps
{
    /// <summary>
    /// BCU "Show items in groups": groups the list by the column it is sorted by.
    /// </summary>
    public class AppGroupDescription : GroupDescription
    {
        public AppGroupDescription(string sortPath)
        {
            this.SortPath = sortPath;
        }

        /// <summary>
        /// The sort column this groups by.
        /// </summary>
        public string SortPath { get; }

        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
        {
            if (item is not AppItemViewModel app)
                return string.Empty;

            return AppGroupKeys.Get(app, this.SortPath);
        }
    }
}
