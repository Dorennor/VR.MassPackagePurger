namespace VR.MassPackagePurger.Startup
{
    /// <summary>
    /// One place Windows starts programs from. Every call reads the current state and changes nothing.
    /// </summary>
    public interface IStartupSource
    {
        StartupKind Kind { get; }

        IReadOnlyList<StartupEntry> Read();
    }
}
