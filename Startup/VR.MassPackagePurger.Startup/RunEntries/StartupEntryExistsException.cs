namespace VR.MassPackagePurger.Startup.RunEntries
{
    /// <summary>
    /// The place an entry should move to already has one with its name; nothing was changed.
    /// </summary>
    public class StartupEntryExistsException : InvalidOperationException
    {
        public StartupEntryExistsException(string path)
            : base($"There is already an entry {path}")
        {
        }
    }
}
