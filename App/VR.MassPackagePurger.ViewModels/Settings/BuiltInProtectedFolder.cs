using CommunityToolkit.Mvvm.ComponentModel;

namespace VR.MassPackagePurger.ViewModels.Settings
{
    /// <summary>
    /// A built-in protected folder in the settings window; unchecked = the user turned it off.
    /// </summary>
    public partial class BuiltInProtectedFolder : ObservableObject
    {
        [ObservableProperty]
        private bool isEnabled;

        public BuiltInProtectedFolder(string path, string reason, bool isEnabled)
        {
            this.Path = path;
            this.Reason = reason;
            this.isEnabled = isEnabled;
        }

        public string Path { get; }

        public string Reason { get; }
    }
}