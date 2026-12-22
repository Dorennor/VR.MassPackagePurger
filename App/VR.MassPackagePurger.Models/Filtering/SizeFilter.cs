namespace VR.MassPackagePurger.Models.Filtering
{
    public enum SizeFilter
    {
        Any,
        Over100Mb,
        Over1Gb,
        Over10Gb,
        Unknown,

        /// <summary>
        /// Own range: <see cref="Settings.FilterSettings.SizeMinBytes"/> to <see cref="Settings.FilterSettings.SizeMaxBytes"/>.
        /// </summary>
        Custom,
    }
}