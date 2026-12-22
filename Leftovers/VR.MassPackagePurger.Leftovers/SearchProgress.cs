namespace VR.MassPackagePurger.Leftovers
{
    /// <summary>
    /// The search goes through all apps for one category after another.
    /// </summary>
    public sealed record SearchProgress(LeftoverCategory Category, string AppName, int Current, int Total);
}
