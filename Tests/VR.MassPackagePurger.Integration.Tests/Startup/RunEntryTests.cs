using System.Diagnostics;

using Microsoft.Win32;

using VR.MassPackagePurger.Integration.Tests.Native;
using VR.MassPackagePurger.Startup.RunEntries;

namespace VR.MassPackagePurger.Integration.Tests.Startup
{
    public class RunEntryTests
    {
        private const string Command = @"""C:\Missing app\tool.exe"" -tray";

        private StartupTestPlace place = null!;

        [SetUp]
        public void SetUp()
        {
            this.place = new StartupTestPlace();
        }

        [TearDown]
        public void TearDown()
        {
            this.place.Dispose();
        }

        [Test]
        public void RegistryValueIsRead()
        {
            this.place.SetValue(@"User\Run", "Tool 2.1", Command);
            var entry = this.place.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(entry.Name, Is.EqualTo("Tool 2.1"));
                Assert.That(entry.ProductName, Is.EqualTo("Tool"));
                Assert.That(entry.Command, Is.EqualTo(Command));
                Assert.That(entry.CommandFilePath, Is.EqualTo(@"C:\Missing app\tool.exe"));
                Assert.That(entry.FullPath, Is.EqualTo(this.place.UserRun.Path + @"\Tool 2.1"));
                Assert.That(entry.IsEnabled, Is.True);
                Assert.That(entry.IsLink, Is.False);
                Assert.That(entry.Exists(), Is.True);
            });
        }

        [Test]
        public void ReadingCreatesNoKeys()
        {
            // BCU created the missing keys while it only listed the entries.
            Assert.Multiple(() =>
            {
                Assert.That(this.place.Read(), Is.Empty);
                Assert.That(this.place.Key.SubKeyCount, Is.Zero);
            });
        }

        [TestCase(0x02, true)]
        [TestCase(0x06, true)]
        [TestCase(0x03, false)]
        [TestCase(0x07, false)]
        public void StateIsReadAsWindowsDoes(byte first, bool expected)
        {
            // BCU took everything but 02 for off, so Windows Security (06) looked disabled.
            this.place.SetValue(@"User\Run", "Tool", Command);
            this.place.SetValue(@"User\Approved\Run", "Tool", new byte[] { first, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);

            Assert.That(this.place.Read().Single().IsEnabled, Is.EqualTo(expected));
        }

        [Test]
        public void SwitchingOffAndOnKeepsTheEntry()
        {
            this.place.SetValue(@"User\Run", "Tool", Command);
            this.place.Read().Single().SetEnabled(false);
            var off = this.place.Read().Single();
            off.SetEnabled(true);

            Assert.Multiple(() =>
            {
                Assert.That(off.Command, Is.EqualTo(Command));
                Assert.That(this.place.Read().Single().IsEnabled, Is.True);
            });
        }

        [Test]
        public void RefreshSeesAChangeMadeElsewhere()
        {
            this.place.SetValue(@"User\Run", "Tool", Command);
            var entry = this.place.Read().Single();
            this.place.Read().Single().SetEnabled(false);
            entry.Refresh();

            Assert.That(entry.IsEnabled, Is.False);
        }

        [Test]
        public void DeleteRemovesTheEntryAndItsState()
        {
            this.place.SetValue(@"User\Run", "Tool", Command);
            this.place.SetValue(@"User\Run", "Other", Command);
            var entry = this.place.Read().Single(found => found.Name == "Tool");
            entry.SetEnabled(false);
            entry.Delete();

            Assert.Multiple(() =>
            {
                Assert.That(entry.Exists(), Is.False);
                Assert.That(this.place.Read().Single().Name, Is.EqualTo("Other"));
                Assert.That(this.place.GetValue(@"User\Approved\Run", "Tool"), Is.Null);
            });
        }

        [Test]
        public void LinkIsReadWithItsArguments()
        {
            var target = this.CreateLink("Програма.lnk", "-tray");
            var entry = this.place.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(entry.Name, Is.EqualTo("Програма"));
                Assert.That(entry.IsLink, Is.True);
                Assert.That(entry.CommandFilePath, Is.EqualTo(target).IgnoreCase);
                Assert.That(entry.Command, Is.EqualTo($"\"{target}\" -tray").IgnoreCase);
            });
        }

        [Test]
        public void AllUsersKeepsValueKindAndState()
        {
            const string command = @"%ProgramFiles%\Tool\tool.exe";
            this.place.SetValue(@"User\Run", "Tool", command, RegistryValueKind.ExpandString);
            var entry = this.place.Read().Single();
            entry.SetEnabled(false);
            entry.SetAllUsers(true);
            var moved = this.place.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(moved.AllUsers, Is.True);
                Assert.That(moved.IsEnabled, Is.False);
                Assert.That(entry.LocationName, Is.EqualTo("Common Run"));
                Assert.That(this.place.GetValue(@"Common\Run", "Tool"), Is.EqualTo(command));
                Assert.That(this.place.GetValue(@"User\Approved\Run", "Tool"), Is.Null);
            });
        }

        [Test]
        public void LinkMovesBetweenFolders()
        {
            this.CreateLink("Tool.lnk", string.Empty);
            this.place.Read().Single().SetAllUsers(true);

            Assert.Multiple(() =>
            {
                Assert.That(File.Exists(Path.Combine(this.place.CommonFolder.Path, "Tool.lnk")), Is.True);
                Assert.That(File.Exists(Path.Combine(this.place.UserFolder.Path, "Tool.lnk")), Is.False);
            });
        }

        [Test]
        public void ExistingEntryIsNotOverwritten()
        {
            this.place.SetValue(@"User\Run", "Tool", Command);
            this.place.SetValue(@"Common\Run", "Tool", "other.exe");
            var entry = this.place.Read().Single(found => !found.AllUsers);

            Assert.Multiple(() =>
            {
                Assert.That(() => entry.SetAllUsers(true), Throws.InstanceOf<StartupEntryExistsException>());
                Assert.That(this.place.GetValue(@"User\Run", "Tool"), Is.EqualTo(Command));
                Assert.That(this.place.GetValue(@"Common\Run", "Tool"), Is.EqualTo("other.exe"));
            });
        }

        [Test]
        public void LinkMovesToTheRegistryWithItsArguments()
        {
            // BCU wrote only the target.
            var target = this.CreateLink("Tool.lnk", "-tray");
            var entry = this.place.Read().Single();
            entry.SetEnabled(false);
            entry.MoveToRegistry();
            var moved = this.place.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(moved.IsLink, Is.False);
                Assert.That(moved.Name, Is.EqualTo("Tool"));
                Assert.That(moved.Command, Is.EqualTo($"\"{target}\" -tray").IgnoreCase);
                Assert.That(moved.IsEnabled, Is.False);
                Assert.That(entry.IsLink, Is.False);
            });
        }

        [Test]
        public void UnreadableLinkIsNotLostWhenMoved()
        {
            // BCU deleted the link and wrote nothing.
            var link = Path.Combine(this.place.UserFolder.Path, "Broken.lnk");
            File.WriteAllText(link, "not a shortcut");
            var entry = this.place.Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(entry.MoveToRegistry, Throws.InvalidOperationException);
                Assert.That(File.Exists(link), Is.True);
            });
        }

        [TestCase(@"""C:\Мої програми\tool.exe"" -a ""b""", RegistryValueKind.String)]
        [TestCase(@"%ProgramFiles%\Утиліта\tool.exe", RegistryValueKind.ExpandString)]
        public void RegistryBackupCanBeImported(string command, RegistryValueKind kind)
        {
            const string name = "Утиліта \\ \"1\"";
            this.place.SetValue(@"User\Run", name, command, kind);
            this.place.SetValue(@"User\Run", "Other", Command);
            var entry = this.place.Read().Single(found => found.Name == name);
            entry.Backup(this.place.Folder);
            entry.Delete();

            var start = new ProcessStartInfo("reg.exe", ["import", Directory.GetFiles(this.place.Folder, "*.reg").Single()]) { CreateNoWindow = true };

            using (var import = Process.Start(start)!)
                import.WaitForExit();

            using var key = this.place.Key.OpenSubKey(@"User\Run")!;

            Assert.Multiple(() =>
            {
                Assert.That(this.place.GetValue(@"User\Run", name), Is.EqualTo(command));
                Assert.That(key.GetValueKind(name), Is.EqualTo(kind));
            });
        }

        [Test]
        public void LinkBackupReplacesAnOlderOne()
        {
            this.CreateLink("Tool.lnk", string.Empty);
            var entry = this.place.Read().Single();
            entry.Backup(this.place.Folder);

            Assert.Multiple(() =>
            {
                Assert.That(() => entry.Backup(this.place.Folder), Throws.Nothing);
                Assert.That(File.Exists(Path.Combine(this.place.Folder, "Startup - Tool.lnk")), Is.True);
            });
        }

        private string CreateLink(string name, string arguments)
        {
            var target = Path.Combine(this.place.Folder, "my tool.exe");
            File.WriteAllText(target, string.Empty);
            TestShortcut.Create(Path.Combine(this.place.UserFolder.Path, name), target, arguments);

            return target;
        }
    }
}
