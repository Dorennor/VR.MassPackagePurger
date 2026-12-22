using CommunityToolkit.Mvvm.ComponentModel;

using VR.MassPackagePurger.Models.Filtering;
using VR.MassPackagePurger.Services.Filtering;

namespace VR.MassPackagePurger.ViewModels.Main
{
    /// <summary>
    /// The size range typed by hand next to the slider ("150 MB", "1,5 GB"): exact, not rounded to the slider's steps.
    /// </summary>
    public partial class MainViewModel
    {
        [ObservableProperty]
        private string sizeFromText = string.Empty;

        [ObservableProperty]
        private string sizeToText = string.Empty;

        [ObservableProperty]
        private string sizeFromUnit = SizeFormatter.Units[2];

        [ObservableProperty]
        private string sizeToUnit = SizeFormatter.Units[3];

        [ObservableProperty]
        private bool isSizeFromInvalid;

        [ObservableProperty]
        private bool isSizeToInvalid;

        public IReadOnlyList<string> SizeUnits { get; } = SizeFormatter.Units;

        private long? exactSizeMin;
        private long? exactSizeMax;
        private bool isWritingSizeTexts;

        partial void OnSizeFromTextChanged(string value)
        {
            this.ApplySizeTexts();
        }

        partial void OnSizeToTextChanged(string value)
        {
            this.ApplySizeTexts();
        }

        partial void OnSizeFromUnitChanged(string value)
        {
            this.ApplySizeTexts();
        }

        partial void OnSizeToUnitChanged(string value)
        {
            this.ApplySizeTexts();
        }

        /// <summary>
        /// Shows the current bounds in the fields; empty means no limit.
        /// </summary>
        private void UpdateSizeTexts(long? min, long? max)
        {
            this.isWritingSizeTexts = true;

            try
            {
                (this.SizeFromText, this.SizeFromUnit) = SplitBound(min, this.SizeFromUnit);
                (this.SizeToText, this.SizeToUnit) = SplitBound(max, this.SizeToUnit);
                this.IsSizeFromInvalid = false;
                this.IsSizeToInvalid = false;
            }
            finally
            {
                this.isWritingSizeTexts = false;
            }
        }

        /// <summary>
        /// Applies the typed bounds while typing; a half-typed value ("1,") only marks the field until it makes sense.
        /// </summary>
        private void ApplySizeTexts()
        {
            if (this.isWritingSizeTexts)
                return;

            var fromOk = SizeParser.TryParse(this.SizeFromText, this.SizeFromUnit, out var min);
            var toOk = SizeParser.TryParse(this.SizeToText, this.SizeToUnit, out var max);
            this.IsSizeFromInvalid = !fromOk;
            this.IsSizeToInvalid = !toOk;

            if (!fromOk || !toOk)
                return;

            this.exactSizeMin = min;
            this.exactSizeMax = max;
            this.isApplyingRange = true;

            try
            {
                this.SizeUpperPosition = SizeScale.ToPosition(max, SizeScale.MaxPosition);
                this.SizeLowerPosition = SizeScale.ToPosition(min, 0);
            }
            finally
            {
                this.isApplyingRange = false;
            }

            this.UpdateSizeRangeCaption();

            if (this.SelectedSizeFilter.Value == SizeFilter.Custom)
                this.OnFilterChanged();
            else
                this.SelectedSizeFilter = this.CustomSizeOption;
        }

        /// <summary>
        /// Number and unit for a field; no limit keeps the field empty and its unit as chosen.
        /// </summary>
        private static (string Text, string Unit) SplitBound(long? bytes, string unit)
        {
            if (bytes is not { } value)
                return (string.Empty, unit);

            var (number, index) = SizeParser.Split(value);

            return (number, SizeFormatter.Units[index]);
        }
    }
}