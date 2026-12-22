namespace VR.MassPackagePurger.Native.Installer
{
    /// <summary>
    /// A component (a set of files or registry values) of an installed product.
    /// </summary>
    /// <param name="Data">What the registry says about its place; null when only the Windows Installer API knows it.</param>
    internal sealed record ComponentRecord(Guid Component, Guid Product, string? Data);
}
