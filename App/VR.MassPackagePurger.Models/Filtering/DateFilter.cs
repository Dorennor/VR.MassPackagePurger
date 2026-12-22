namespace VR.MassPackagePurger.Models.Filtering
{
    public enum DateFilter
    {
        Any,
        Last7Days,
        Last30Days,
        LastYear,
        OlderThanYear,
        Unknown,

        /// <summary>
        /// Own range: <see cref="Settings.FilterSettings.DateFrom"/> to <see cref="Settings.FilterSettings.DateTo"/>.
        /// </summary>
        Custom,
    }
}