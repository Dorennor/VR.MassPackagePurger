using System.Runtime.InteropServices;

using Microsoft.Extensions.Logging;
using Microsoft.Win32.TaskScheduler;

using Task = Microsoft.Win32.TaskScheduler.Task;

namespace VR.MassPackagePurger.Startup.Tasks
{
    public class ScheduledTasks : IScheduledTasks
    {
        private readonly ILogger<ScheduledTasks> logger;

        public ScheduledTasks(ILogger<ScheduledTasks> logger)
        {
            this.logger = logger;
        }

        public IReadOnlyList<ScheduledTask> GetRootTasks()
        {
            using var service = new TaskService();
            var tasks = new List<ScheduledTask>();
            this.ReadTasks(service.RootFolder, tasks);

            return tasks;
        }

        public IReadOnlyList<ScheduledTask> GetFolderTasks()
        {
            const string windowsFolder = "Microsoft";

            using var service = new TaskService();
            var tasks = new List<ScheduledTask>();
            var folders = new Queue<TaskFolder>(service.RootFolder.SubFolders.Where(folder => !folder.Name.Equals(windowsFolder, StringComparison.OrdinalIgnoreCase)));

            while (folders.TryDequeue(out var folder))
            {
                using (folder)
                {
                    this.ReadTasks(folder, tasks);

                    foreach (var child in folder.SubFolders)
                        folders.Enqueue(child);
                }
            }

            return tasks;
        }

        private void ReadTasks(TaskFolder folder, List<ScheduledTask> tasks)
        {
            foreach (var task in folder.Tasks)
            {
                using (task)
                {
                    if (this.TryRead(task) is { } read)
                        tasks.Add(read);
                }
            }
        }

        public ScheduledTask? Find(string path)
        {
            using var service = new TaskService();
            using var task = service.GetTask(path);

            if (task is null)
                return null;

            return this.TryRead(task);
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
        private ScheduledTask? TryRead(Task task)
        {
            try
            {
                return new ScheduledTask(task.Name, task.Path, task.Xml, task.Enabled);
            }
            catch (Exception ex) when (ex is COMException or IOException or InvalidCastException or UnauthorizedAccessException)
            {
                this.logger.LogWarning("A scheduled task can't be read: {Reason}", ex.Message);

                return null;
            }
        }
    }
}
