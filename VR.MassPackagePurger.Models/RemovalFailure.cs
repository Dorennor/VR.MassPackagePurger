namespace VR.MassPackagePurger.Models
{
    /// <summary>
    /// A file or folder that could not be deleted, and why.
    /// </summary>
    public sealed record RemovalFailure(string Path, string Reason);
}
