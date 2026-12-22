/*
    Based on Bulk Crap Uninstaller, Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Rewritten in 2026 by Dorennor for Mass Package Purger.
*/

using System.Xml;
using System.Xml.Linq;

using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Startup.Tasks
{
    public class TaskEntrySource : IStartupSource
    {
        private readonly IScheduledTasks tasks;

        public TaskEntrySource(IScheduledTasks tasks)
        {
            this.tasks = tasks;
        }

        public StartupKind Kind => StartupKind.ScheduledTask;

        public IReadOnlyList<StartupEntry> Read()
        {
            return [.. CreateEntries(this.tasks, this.tasks.GetRootTasks())];
        }

        public static IEnumerable<StartupEntry> CreateEntries(IScheduledTasks tasks, IReadOnlyList<ScheduledTask> found)
        {
            return found.SelectMany(task => ReadCommands(task).Select(command => new TaskEntry(tasks, task, command)));
        }

        private static List<ProgramCommand> ReadCommands(ScheduledTask task)
        {
            XElement? root;

            try
            {
                root = XDocument.Parse(task.Xml).Root;
            }
            catch (XmlException)
            {
                return [];
            }

            if (root is null)
                return [];

            var commands = new List<ProgramCommand>();

            foreach (var action in root.Elements(root.Name.Namespace + "Actions").Elements())
            {
                var command = action.Element(root.Name.Namespace + "Command")?.Value;

                if (!string.IsNullOrEmpty(command))
                    commands.Add(new ProgramCommand(command, action.Element(root.Name.Namespace + "Arguments")?.Value ?? string.Empty));
            }

            return commands;
        }
    }
}
