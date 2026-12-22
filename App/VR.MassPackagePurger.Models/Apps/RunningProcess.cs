namespace VR.MassPackagePurger.Models.Apps
{
    /// <summary>
    /// A process that uses files of the apps being removed.
    /// </summary>
    /// <param name="Id">Process id.</param>
    /// <param name="Name">Process name.</param>
    /// <param name="Path">Its executable.</param>
    /// <param name="WindowTitle">Main window title, empty for background processes.</param>
    public sealed record RunningProcess(int Id, string Name, string Path, string WindowTitle);
}