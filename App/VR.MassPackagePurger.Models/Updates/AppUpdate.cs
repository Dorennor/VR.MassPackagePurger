namespace VR.MassPackagePurger.Models.Updates
{
    /// <summary>
    /// A newer release of this app.
    /// </summary>
    /// <param name="Notes">What is new, as plain text.</param>
    /// <param name="Page">The release in the browser.</param>
    /// <param name="Setup">The installer.</param>
    /// <param name="Sha256">Of the installer, in hex.</param>
    public sealed record AppUpdate(Version Version, string Notes, Uri Page, Uri Setup, string Sha256);
}
