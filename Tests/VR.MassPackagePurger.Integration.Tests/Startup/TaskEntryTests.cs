using System.Xml.Linq;

using VR.MassPackagePurger.Startup.Tasks;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    public class TaskEntryTests
    {
        private const string Exec = "<Exec><Command>\"%windir%\\Мій tool.exe\"</Command><Arguments>-a b</Arguments></Exec>";

        private readonly FakeScheduledTasks tasks = new();
        private TaskEntrySource source = null!;

        [SetUp]
        public void SetUp()
        {
            this.tasks.Tasks.Clear();
            this.source = new(this.tasks);
        }

        [Test]
        public void ProgramOfTheTaskIsRead()
        {
            this.AddTask("Updater", Exec);
            var entry = this.source.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(entry.Name, Is.EqualTo("Updater"));
                Assert.That(entry.FullPath, Is.EqualTo(@"\Updater"));
                Assert.That(entry.LocationPath, Is.EqualTo(@"\"));
                Assert.That(entry.Command, Is.EqualTo("\"%windir%\\Мій tool.exe\" -a b"));
                Assert.That(entry.CommandFilePath, Is.EqualTo(Environment.ExpandEnvironmentVariables(@"%windir%\Мій tool.exe")));
                Assert.That(entry.IsEnabled, Is.True);
            });
        }

        [Test]
        public void EveryProgramIsAnEntryAndOtherActionsAreNot()
        {
            this.AddTask("Two", Exec + "<ComHandler><ClassId>{0}</ClassId></ComHandler>" + Exec);
            this.AddTask("None", string.Empty);
            this.tasks.Tasks.Add(new("Broken", @"\Broken", "<Task", true));

            Assert.That(this.source.Read().Select(entry => entry.Name), Is.EqualTo((string[])["Two", "Two"]));
        }

        [Test]
        public void ChangesReachTheTask()
        {
            this.AddTask("Updater", Exec);
            var entry = this.source.Read().Single();
            entry.SetEnabled(false);
            var isEnabled = this.tasks.Tasks[0].IsEnabled;
            entry.Delete();

            Assert.Multiple(() =>
            {
                Assert.That(isEnabled, Is.False);
                Assert.That(entry.Exists(), Is.False);
            });
        }

        [Test]
        public void FailedSwitchIsNotHidden()
        {
            // BCU only logged it, and the window showed nothing.
            this.AddTask("Updater", Exec);
            var entry = this.source.Read().Single();
            this.tasks.Tasks.Clear();

            Assert.Multiple(() =>
            {
                Assert.That(() => entry.SetEnabled(false), Throws.InstanceOf<IOException>());
                Assert.That(entry.IsEnabled, Is.True);
            });
        }

        [Test]
        public void BackupIsTheTaskAsXml()
        {
            var folder = Directory.CreateTempSubdirectory("MppTask_").FullName;

            try
            {
                this.AddTask("Updater", Exec);
                this.source.Read().Single().Backup(folder);

                Assert.That(XDocument.Load(Path.Combine(folder, "Task - Updater.xml")).Root!.Value, Does.Contain("Мій tool.exe"));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        private void AddTask(string name, string actions)
        {
            this.tasks.Tasks.Add(new(name, '\\' + name, "<?xml version=\"1.0\" encoding=\"UTF-16\"?>"
                + $"<Task xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><Actions>{actions}</Actions></Task>", true));
        }
    }
}
