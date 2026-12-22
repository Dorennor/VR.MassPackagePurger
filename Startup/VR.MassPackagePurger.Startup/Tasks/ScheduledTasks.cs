using System.Diagnostics;
using System.Runtime.InteropServices;

using Microsoft.Win32.TaskScheduler;

using Task = Microsoft.Win32.TaskScheduler.Task;

namespace VR.MassPackagePurger.Startup.Tasks
{
    public class ScheduledTasks : IScheduledTasks
    {
        public IReadOnlyList<ScheduledTask> GetRootTasks()
        {
            using var service = new TaskService();
            var tasks = new List<ScheduledTask>();

            foreach (var task in service.RootFolder.Tasks)
            {
                using (task)
                {
                    if (TryRead(task) is { } read)
                        tasks.Add(read);
                }
            }

            return tasks;
        }

        public ScheduledTask? Find(string path)
        {
            using var service = new TaskService();
            using var task = service.GetTask(path);

            if (task is null)
                return null;

            return TryRead(task);
        }

        public void SetEnabled(string path, bool enabled)
        {
            using var service = new TaskService();
            using var task = GetExisting(service, path);
            task.Enabled = enabled;
        }

        public void Delete(string path)
        {
            using var service = new TaskService();
            using var task = GetExisting(service, path);
            task.Folder.DeleteTask(task.Name, false);
        }

        private static Task GetExisting(TaskService service, string path)
        {
            return service.GetTask(path) ?? throw new FileNotFoundException($"The task is gone: {path}");
        }

        /// <summary>
        /// Null for a task that can't be read (damaged, or not visible to this user).
        /// </summary>
        private static ScheduledTask? TryRead(Task task)
        {
            try
            {
                return new ScheduledTask(task.Name, task.Path, task.Xml, task.Enabled);
            }
            catch (Exception ex) when (ex is COMException or IOException or InvalidCastException or UnauthorizedAccessException)
            {
                Trace.WriteLine($"A scheduled task could not be read: {ex.Message}");

                return null;
            }
        }
    }
}
