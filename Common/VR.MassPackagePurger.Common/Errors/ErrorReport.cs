namespace VR.MassPackagePurger.Common.Errors
{
    /// <summary>
    /// A survived problem: where it happened (app source, scanner, ...) and what went wrong.
    /// </summary>
    public sealed record ErrorReport(string Context, Exception Exception);
}
