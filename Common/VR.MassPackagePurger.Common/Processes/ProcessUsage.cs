namespace VR.MassPackagePurger.Common.Processes
{
    /// <summary>
    /// What a process has used since it started.
    /// </summary>
    public readonly record struct ProcessUsage(TimeSpan ProcessorTime, long TransferredBytes);
}
