namespace VR.MassPackagePurger.Models.Uninstall
{
    /// <summary>
    /// One line of what the uninstaller automation is doing; a failed or succeeded one is the last.
    /// </summary>
    public sealed record AutomationUpdate(AutomationUpdateKind Kind, string Message);
}
