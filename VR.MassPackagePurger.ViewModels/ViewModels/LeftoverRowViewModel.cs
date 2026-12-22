using System.Windows.Media;

using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.ViewModels.Helpers;

using Wpf.Ui.Controls;

namespace VR.MassPackagePurger.ViewModels
{
    public partial class LeftoverRowViewModel : ObservableObject
    {
        [ObservableProperty]
        private bool isChecked;

        public LeftoverRowViewModel(LeftoverItem item, LeftoverConfidence preselectFrom)
        {
            this.Item = item;

            // Only items the search is sure enough about start checked (Settings: Leftovers); others need a look first.
            this.isChecked = item.Confidence >= preselectFrom;
        }

        public LeftoverItem Item { get; }

        public string AppName => this.Item.AppName;

        public string Location => this.Item.Location;

        public string Category => this.Item.Category;

        public string Reasons => this.Item.Reasons;

        public LeftoverConfidence Confidence => this.Item.Confidence;

        public string ConfidenceText => StateStyles.GetText(this.Item.Confidence);

        public Brush ConfidenceBrush => StateStyles.GetBrush(this.Item.Confidence);

        public SymbolRegular KindSymbol
        {
            get
            {
                switch (this.Item.Kind)
                {
                    case LeftoverKind.Folder:
                        return SymbolRegular.Folder24;

                    case LeftoverKind.File:
                        return SymbolRegular.Document24;

                    case LeftoverKind.RegistryKey:
                    case LeftoverKind.RegistryValue:
                        return SymbolRegular.Key24;

                    case LeftoverKind.Startup:
                        return SymbolRegular.Rocket24;

                    default:
                        return SymbolRegular.Settings24;
                }
            }
        }

        /// <summary>
        /// App, confidence and path in one line, for copying and the export.
        /// </summary>
        public string Describe()
        {
            return $"{this.AppName} - {this.ConfidenceText} - {this.Location}";
        }
    }
}