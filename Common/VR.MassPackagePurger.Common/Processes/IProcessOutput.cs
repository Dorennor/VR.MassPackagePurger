namespace VR.MassPackagePurger.Common.Processes
{
    /// <summary>
    /// Runs a console program without a window and returns what it printed.
    /// </summary>
    public interface IProcessOutput
    {
        string Read(string fileName, string arguments);
    }
}
