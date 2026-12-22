using CommunityToolkit.Mvvm.ComponentModel;

namespace VR.MassPackagePurger.ViewModels.Settings
{
    /// <summary>
    /// An on/off setting shown in a generated list (Settings → Interface → what the list shows).
    /// </summary>
    public class SettingToggle : ObservableObject
    {
        private readonly Func<bool> read;
        private readonly Action<bool> write;

        public SettingToggle(string title, Func<bool> read, Action<bool> write)
        {
            this.Title = title;
            this.read = read;
            this.write = write;
        }

        public string Title { get; }

        public bool IsOn
        {
            get => this.read();
            set
            {
                this.write(value);
                this.OnPropertyChanged();
            }
        }

        public void Refresh()
        {
            this.OnPropertyChanged(nameof(this.IsOn));
        }
    }
}