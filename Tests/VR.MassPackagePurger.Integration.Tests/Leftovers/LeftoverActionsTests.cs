using Microsoft.Win32;

using VR.MassPackagePurger.Common.Commands;
using VR.MassPackagePurger.Common.Processes;
using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Native.Shell;
using VR.MassPackagePurger.Startup;
using VR.MassPackagePurger.Tests.Shared;

namespace VR.MassPackagePurger.Integration.Tests.Leftovers
{
    /// <summary>
    /// Backups are proven by importing them again. Only our own temporary key is changed.
    /// </summary>
    public class LeftoverActionsTests
    {
        private static readonly LeftoverApp App = TestApps.Create("Studio: Pro");

        private LeftoverTestPlace place;
        private LeftoverActions actions;

        [SetUp]
        public void SetUp()
        {
            this.place = new();
            this.actions = Create(new SystemProcessRunner());
        }

        [TearDown]
        public void TearDown()
        {
            this.place.Dispose();
        }

        [Test]
        public void KeyComesBackFromItsBackup()
        {
            this.place.SetValue(@"Studio\Inner", "Name", "Значення");
            var leftover = new RegistryKeyLeftover(this.place.KeyName("Studio"), App, LeftoverCategory.Registry);

            this.actions.Backup(leftover, this.place.Folder);
            this.actions.Remove(leftover);
            var isGone = !this.place.HasKey("Studio");
            this.ImportBackup();

            Assert.Multiple(() =>
            {
                Assert.That(isGone, Is.True);
                Assert.That(this.GetValue(@"Studio\Inner", "Name"), Is.EqualTo("Значення"));
            });
        }

        private static IEnumerable<TestCaseData> Values =>
        [
            new(@"C:\a ""b""", RegistryValueKind.String),
            new("%TEMP%", RegistryValueKind.ExpandString),
            new((string[])["one", "two"], RegistryValueKind.MultiString),
            new(-5, RegistryValueKind.DWord),
            new(1L << 40, RegistryValueKind.QWord),
            new((byte[])[0, 1, 255], RegistryValueKind.Binary),
            new((byte[])[], RegistryValueKind.None),
        ];

        [TestCaseSource(nameof(Values))]
        public void ValueOfAnyKindComesBackFromItsBackup(object value, RegistryValueKind kind)
        {
            const string name = @"C:\Apps\""x"".exe";
            this.place.SetValue("Values", name, value, kind);
            this.place.SetValue("Values", "Other", "stays");
            var leftover = new RegistryValueLeftover(this.place.KeyName("Values"), name, App, LeftoverCategory.UserAssist);

            this.actions.Backup(leftover, this.place.Folder);
            this.actions.Remove(leftover);
            var afterRemoval = this.GetValue("Values", name);
            this.ImportBackup();

            using var key = this.place.Key.OpenSubKey("Values")!;

            Assert.Multiple(() =>
            {
                Assert.That(afterRemoval, Is.Null);
                Assert.That(key.GetValueKind(name), Is.EqualTo(kind));
                Assert.That(this.GetValue("Values", name), Is.EqualTo(value));
                Assert.That(this.GetValue("Values", "Other"), Is.EqualTo("stays"));
            });
        }

        [Test]
        public void KeyWithASlashInItsNameIsRemovedAlone()
        {
            this.place.SetValue("Keys\\a/b", "x", "1");
            this.place.SetValue("Keys\\a", "x", "1");

            this.actions.Remove(new RegistryKeyLeftover(this.place.KeyName("Keys\\a/b"), App, LeftoverCategory.Registry));

            Assert.Multiple(() =>
            {
                Assert.That(this.place.HasKey("Keys\\a/b"), Is.False);
                Assert.That(this.place.HasKey("Keys\\a"), Is.True);
            });
        }

        [Test]
        public void ItemsThatAreGoneAreNoFailure()
        {
            Leftover[] gone =
            [
                new RegistryKeyLeftover(this.place.KeyName(@"Gone\Key"), App, LeftoverCategory.Registry),
                new RegistryValueLeftover(this.place.KeyName("Gone"), "Value", App, LeftoverCategory.Registry),
                new FileSystemLeftover(new DirectoryInfo(Path.Combine(this.place.Folder, "Gone")), App, LeftoverCategory.Files),
            ];

            Assert.Multiple(() =>
            {
                foreach (var leftover in gone)
                {
                    Assert.DoesNotThrow(() => this.actions.Backup(leftover, this.place.Folder), leftover.Location);
                    Assert.DoesNotThrow(() => this.actions.Remove(leftover), leftover.Location);
                }
            });
        }

        /// <summary>
        /// A network path has no Recycle Bin.
        /// </summary>
        [Test]
        public void WhatTheRecycleBinCannotTakeIsDeletedOnlyWhenAsked()
        {
            var file = this.place.AddFile(@"Studio\a.txt");
            var folder = $@"\\localhost\{file[0]}${Path.GetDirectoryName(file)![2..]}";

            if (!Directory.Exists(folder))
                Assert.Ignore("The administrative share is not available.");

            var leftover = new FileSystemLeftover(new DirectoryInfo(folder), App, LeftoverCategory.Files);

            var error = Assert.Throws<LeftoverRemovalException>(() => this.actions.Remove(leftover));
            var wasKept = File.Exists(file);
            this.actions.Remove(leftover, true);

            Assert.Multiple(() =>
            {
                Assert.That(error!.Problem, Is.EqualTo(LeftoverRemovalProblem.NoRecycleBin));
                Assert.That(wasKept, Is.True);
                Assert.That(File.Exists(file), Is.False);
                Assert.That(RecycleBin.CanHold(folder, 1), Is.False);
            });
        }

        [Test]
        public void FileInUseIsNoSuccess()
        {
            var file = this.place.AddFile("a.txt");
            using var user = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None);

            var error = Assert.Throws<LeftoverRemovalException>(() => this.actions.Remove(new FileSystemLeftover(new FileInfo(file), App, LeftoverCategory.Files)));

            Assert.That(error!.Problem, Is.EqualTo(LeftoverRemovalProblem.StillThere));
        }

        [Test]
        public void KeyAboveTheAppsIsRefused()
        {
            // A key that doesn't exist: nothing is lost if the refusal ever fails
            var leftover = new RegistryKeyLeftover(@"HKEY_CURRENT_USER\VR.MassPackagePurger.NotThere", App, LeftoverCategory.Registry);

            Assert.Throws<InvalidOperationException>(() => this.actions.Remove(leftover));
        }

        [Test]
        public void CommandThatFailsIsAFailure()
        {
            var runner = new FakeProcessRunner();
            var command = new CommandLeftover(new ProgramCommand("choco.exe", "uninstall studio -n"), App);
            Create(runner).Remove(command);
            runner.OnStart = _ => FakeProcess.Exited(1);

            Assert.Multiple(() =>
            {
                Assert.That(runner.Commands, Is.EqualTo((string[])["choco.exe|uninstall studio -n"]));
                Assert.Throws<InvalidOperationException>(() => Create(runner).Remove(command));
            });
        }

        [Test]
        public void BackupThatFailsIsAFailure()
        {
            this.place.SetValue("Studio", "Name", "x");
            var runner = new FakeProcessRunner { OnStart = _ => FakeProcess.Exited(1) };
            var leftover = new RegistryKeyLeftover(this.place.KeyName("Studio"), App, LeftoverCategory.Registry);

            Assert.Throws<IOException>(() => Create(runner).Backup(leftover, this.place.Folder));
        }

        private static LeftoverActions Create(IProcessRunner runner)
        {
            return new(runner, new StartupDefinitions(runner));
        }

        private object? GetValue(string subKey, string name)
        {
            using var key = this.place.Key.OpenSubKey(subKey);

            return key?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        }

        private void ImportBackup()
        {
            var file = Directory.GetFiles(this.place.Folder, "*.reg", SearchOption.AllDirectories).Single();
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("reg.exe", ["import", file]) { CreateNoWindow = true })!;
            process.WaitForExit();

            Assert.That(process.ExitCode, Is.Zero);
        }
    }
}