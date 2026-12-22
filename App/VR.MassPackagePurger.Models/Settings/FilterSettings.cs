using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Models.Filtering;

namespace VR.MassPackagePurger.Models.Settings
{
    public class FilterSettings
    {
        public bool ShowSystemComponents { get; set; }

        public bool ShowUpdates { get; set; }

        public bool ShowProtected { get; set; }

        /// <summary>
        /// Tweaks (BCU: Windows settings presented as apps). Hidden by default, as in BCU.
        /// </summary>
        public bool ShowTweaks { get; set; }

        /// <summary>
        /// Apps whose uninstaller is missing or broken.
        /// </summary>
        public bool ShowInvalid { get; set; } = true;

        public bool HideMicrosoft { get; set; }

        public ShowOnlyFilter ShowOnly { get; set; }

        public SearchComparison SearchComparison { get; set; }

        public SearchTarget SearchTarget { get; set; }

        public bool InvertSearch { get; set; }

        public List<AppSource> HiddenSources { get; set; } = [];

        /// <summary>
        /// Excel-style column filters: values hidden per column (by sort path).
        /// </summary>
        public Dictionary<string, List<string>> ColumnFilters { get; set; } = [];

        public SizeFilter Size { get; set; }

        public DateFilter InstallDate { get; set; }

        /// <summary>
        /// Lower bound for <see cref="SizeFilter.Custom"/>; null = none.
        /// </summary>
        public long? SizeMinBytes { get; set; }

        /// <summary>
        /// Upper bound for <see cref="SizeFilter.Custom"/>; null = none.
        /// </summary>
        public long? SizeMaxBytes { get; set; }

        /// <summary>
        /// First day for <see cref="DateFilter.Custom"/>; null = none.
        /// </summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>
        /// Last day (inclusive) for <see cref="DateFilter.Custom"/>; null = none.
        /// </summary>
        public DateTime? DateTo { get; set; }
    }
}