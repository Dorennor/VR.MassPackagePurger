using VR.MassPackagePurger.Models.Properties;

namespace VR.MassPackagePurger.ViewModels.Apps
{
    /// <summary>
    /// One tab of the Properties window: its rows, or a message when there is nothing to show.
    /// </summary>
    public class PropertyTabViewModel
    {
        public PropertyTabViewModel(string key, string title, IReadOnlyList<PropertyRow> rows, string message)
        {
            this.Key = key;
            this.Title = title;
            this.Rows = rows;
            this.Message = message;
        }

        /// <summary>
        /// Stable id ("Overview", "Registry"...) so the same tab stays open when another app is picked.
        /// </summary>
        public string Key { get; }

        public string Title { get; }

        public IReadOnlyList<PropertyRow> Rows { get; }

        public string Message { get; }

        public bool HasRows => this.Rows.Count > 0;
    }
}