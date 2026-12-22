using System.Windows.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.ViewModels
{
    /// <summary>
    /// A row of the startup manager. Toggling <see cref="IsEnabled"/> applies the change at once through the owner.
    /// </summary>
    public class StartupItemViewModel : ObservableObject
    {
        private readonly Func<StartupItemViewModel, bool, bool> setEnabled;
        private ImageSource? icon;
        private bool iconLoaded;

        public StartupItemViewModel(StartupItem item, Func<StartupItemViewModel, bool, bool> setEnabled)
        {
            this.Item = item;
            this.setEnabled = setEnabled;
            this.KindText = Loc.Get("StartupKind_" + item.Kind);
        }

        public StartupItem Item { get; }

        public string Name => this.Item.Name;

        public string Publisher => this.Item.Publisher;

        public string Location
        {
            get
            {
                if (this.Item.Location.Length > 0)
                    return this.Item.Location;

                return this.KindText;
            }
        }

        public string LocationPath => this.Item.FullPath;

        public string Command => this.Item.Command;

        public string KindText { get; }

        public bool AllUsers => this.Item.AllUsers;

        public ImageSource? Icon
        {
            get
            {
                if (!this.iconLoaded)
                {
                    this.icon = IconConverter.ToImageSource(this.Item.Icon);
                    this.iconLoaded = true;
                }

                return this.icon;
            }
        }

        public bool IsEnabled
        {
            get => this.Item.IsEnabled;
            set
            {
                if (value != this.Item.IsEnabled && this.setEnabled(this, value))
                    this.Refresh();
                else
                    this.OnPropertyChanged();
            }
        }

        /// <summary>
        /// Raises every property after the entry changed (enabled, moved, all users).
        /// </summary>
        public void Refresh()
        {
            this.OnPropertyChanged(string.Empty);
        }
    }
}