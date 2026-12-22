namespace VR.MassPackagePurger.Startup.Tasks
{
    /// <summary>
    /// A task as Task Scheduler describes it; <see cref="Path"/> includes its folder and name.
    /// </summary>
    public record ScheduledTask(string Name, string Path, string Xml, bool IsEnabled);
}
