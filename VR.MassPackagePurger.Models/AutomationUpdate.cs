using VR.MassPackagePurger.Models.Enums;

namespace VR.MassPackagePurger.Models
{
    /// <summary>
    /// One line of what the uninstaller automation is doing; a failed or succeeded one is the last.
    /// </summary>
    public sealed record AutomationUpdate(AutomationUpdateKind Kind, string Message);
}
