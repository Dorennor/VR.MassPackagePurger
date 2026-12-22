/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/


using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Startup.Tasks
{
    /// <summary>
    /// A program started by a scheduled task; a task with several actions gives one entry for each.
    /// </summary>
    public class TaskEntry : StartupEntry
    {
        private readonly IScheduledTasks tasks;
        private readonly string taskPath;

        public TaskEntry(IScheduledTasks tasks, ScheduledTask task, ProgramCommand command)
            : base(task.Name, task.Name, string.Empty, Path.GetDirectoryName(task.Path) ?? @"\")
        {
            this.tasks = tasks;
            this.taskPath = task.Path;
            this.IsEnabled = task.IsEnabled;
            this.Command = command.ToString();
            this.CommandFilePath = Environment.ExpandEnvironmentVariables(command.FileName);
            this.ReadProgramFile();
        }

        public override StartupKind Kind => StartupKind.ScheduledTask;

        public override string FullPath => this.taskPath;

        public override void Refresh()
        {
            this.IsEnabled = this.tasks.Find(this.taskPath) is { IsEnabled: true };
        }

        public override void SetEnabled(bool enabled)
        {
            this.tasks.SetEnabled(this.taskPath, enabled);
            this.IsEnabled = enabled;
        }

        public override void Delete()
        {
            this.tasks.Delete(this.taskPath);
        }

        public override bool Exists()
        {
            return this.tasks.Find(this.taskPath) is not null;
        }

        public override void Backup(string folder)
        {
            var task = this.tasks.Find(this.taskPath) ?? throw new FileNotFoundException($"The task is gone: {this.taskPath}");

            // The XML declares UTF-16, and Task Scheduler refuses to import it in another encoding
            File.WriteAllText(GetBackupPath(folder, "Task", this.Name, ".xml"), task.Xml, System.Text.Encoding.Unicode);
        }
    }
}
