using VR.MassPackagePurger.Startup.Tasks;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    internal sealed class FakeScheduledTasks : IScheduledTasks
    {
        public List<ScheduledTask> Tasks { get; } = [];

        public List<ScheduledTask> FolderTasks { get; } = [];

        public IReadOnlyList<ScheduledTask> GetRootTasks()
        {
            return [.. this.Tasks];
        }

        public IReadOnlyList<ScheduledTask> GetFolderTasks()
        {
            return [.. this.FolderTasks];
        }

        public ScheduledTask? Find(string path)
        {
            return this.Tasks.Find(task => task.Path == path);
        }

        public void SetEnabled(string path, bool enabled)
        {
            var index = this.Tasks.FindIndex(task => task.Path == path);

            if (index < 0)
                throw new FileNotFoundException(path);

            this.Tasks[index] = this.Tasks[index] with { IsEnabled = enabled };
        }

        public void Delete(string path)
        {
            this.Tasks.RemoveAll(task => task.Path == path);
        }
    }
}
