namespace VR.MassPackagePurger.Apps
{
    /// <summary>
    /// Finds the apps of one store, package manager or Windows list. Empty when it is not on this PC; throws when it is but
    /// can't be read.
    /// </summary>
    public interface IAppSource
    {
        AppSourceKind Kind { get; }

        IReadOnlyList<AppEntry> Read();
    }
}
