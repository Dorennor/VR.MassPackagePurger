namespace VR.MassPackagePurger.Models.Apps
{
    public readonly record struct InstallDateResult(DateTime? Date, InstallDateSource Source, bool HasTime = false)
    {
        public static InstallDateResult Unknown { get; } = new(null, InstallDateSource.Unknown);
    }
}