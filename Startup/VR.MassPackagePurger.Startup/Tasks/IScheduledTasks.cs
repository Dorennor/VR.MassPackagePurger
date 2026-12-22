namespace VR.MassPackagePurger.Startup.Tasks
{
    /// <summary>
    /// Windows Task Scheduler. Changes throw when the task is gone or access is denied.
    /// </summary>
    public interface IScheduledTasks
    {
        /// <summary>
        /// Tasks of the root folder, where programs usually put theirs.
        /// </summary>
        IReadOnlyList<ScheduledTask> GetRootTasks();

        /// <summary>
        /// Tasks in the folders below, without those of Windows ("\Microsoft").
        /// </summary>
        IReadOnlyList<ScheduledTask> GetFolderTasks();

        ScheduledTask? Find(string path);

        void SetEnabled(string path, bool enabled);

        void Delete(string path);
    }
}
