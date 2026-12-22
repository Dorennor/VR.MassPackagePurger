using System.Windows;
using System.Windows.Controls;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.UI.Views
{
    /// <summary>
    /// Where Tools → Find orphaned folders looks.
    /// </summary>
    public partial class OrphanScopeWindow
    {
        private static readonly OrphanLocations[] Order =
        [
            OrphanLocations.ProgramFiles,
            OrphanLocations.ProgramData,
            OrphanLocations.AppDataRoaming,
            OrphanLocations.AppDataLocal,
            OrphanLocations.AppDataLocalLow,
            OrphanLocations.GameSaves,
            OrphanLocations.SteamLibraries,
        ];

        private readonly Dictionary<OrphanLocations, CheckBox> boxes = [];

        public OrphanScopeWindow(OrphanLocations current)
        {
            this.InitializeComponent();

            foreach (var location in Order)
            {
                var box = new CheckBox
                {
                    Margin = new(0, 0, 0, 10),
                    IsChecked = current.HasFlag(location),
                    Content = new StackPanel
                    {
                        Children =
                        {
                            new TextBlock { Text = Loc.Get("Leftover_Cat_" + location) },
                            new TextBlock
                            {
                                Text = Loc.Get("Orphan_Note_" + location),
                                TextWrapping = TextWrapping.Wrap,
                                Foreground = (System.Windows.Media.Brush)this.FindResource("TextFillColorSecondaryBrush"),
                                FontSize = 12,
                            },
                        },
                    },
                };

                box.Checked += (_, _) => this.UpdateSearchButton();
                box.Unchecked += (_, _) => this.UpdateSearchButton();
                this.boxes[location] = box;
                this.LocationsPanel.Children.Add(box);
            }

            this.UpdateSearchButton();
        }

        public OrphanLocations Locations
        {
            get
            {
                var result = OrphanLocations.None;

                foreach (var (location, box) in this.boxes)
                {
                    if (box.IsChecked == true)
                        result |= location;
                }

                return result;
            }
        }

        private void UpdateSearchButton()
        {
            this.SearchButton.IsEnabled = this.Locations != OrphanLocations.None;
        }

        private void OnSearchClick(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }
    }
}