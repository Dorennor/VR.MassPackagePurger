namespace VR.MassPackagePurger.Leftovers.Places
{
    /// <summary>
    /// What only the app's own files tell, so it has to be read before they are gone.
    /// </summary>
    /// <param name="Signer">Whose certificate signed its programs; empty when unknown.</param>
    /// <param name="InstalledAt">When its folder was created, in UTC.</param>
    /// <param name="ProgramNames">What its programs are called.</param>
    public sealed record AppTraces(IReadOnlyList<AppPlace> Places, string Signer = "", DateTime? InstalledAt = null, IReadOnlySet<string>? ProgramNames = null)
    {
        public static AppTraces None { get; } = new([]);
    }
}