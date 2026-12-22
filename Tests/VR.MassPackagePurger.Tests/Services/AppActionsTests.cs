using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Services;
using VR.MassPackagePurger.Tests.Shared;

namespace VR.MassPackagePurger.Tests.Services
{
    public class AppActionsTests
    {
        private const string ProductCode = "{A5DFFAED-47E1-4864-9165-E3DC908646FA}";

        private FakeProcessRunner runner = new();
        private AppActions actions = new(new FakeProcessRunner());

        [SetUp]
        public void CreateActions()
        {
            this.runner = new FakeProcessRunner();
            this.actions = new AppActions(this.runner);
        }

        [TestCase(MsiAction.Configure, "/I" + ProductCode)]
        [TestCase(MsiAction.Uninstall, "/X" + ProductCode)]
        [TestCase(MsiAction.QuietUninstall, "/X" + ProductCode + " /qb")]
        public void MsiActionRunsExactlyThisCommand(MsiAction action, string arguments)
        {
            this.actions.RunMsiExec(CreateApp(productCode: ProductCode), action);

            Assert.That(this.runner.Commands, Is.EqualTo((string[])["msiexec.exe|" + arguments]));
        }

        [Test]
        public void ModifySplitsTheCommandAndUsesTheShell()
        {
            this.actions.Modify(CreateApp(modifyPath: "\"C:\\Apps\\setup.exe\" --modify"));

            Assert.Multiple(() =>
            {
                Assert.That(this.runner.Commands, Is.EqualTo((string[])[@"C:\Apps\setup.exe|--modify"]));
                Assert.That(this.runner.Started[0].UseShellExecute, Is.True);
            });
        }

        [Test]
        public void MissingCommandOrProductCodeStartsNothing()
        {
            Assert.Multiple(() =>
            {
                Assert.Throws<InvalidOperationException>(() => this.actions.Modify(CreateApp()));
                Assert.Throws<InvalidOperationException>(() => this.actions.RunMsiExec(CreateApp(), MsiAction.Uninstall));
                Assert.That(this.runner.Started, Is.Empty);
            });
        }

        [Test]
        public void TakeOwnershipQuotesTheFolder()
        {
            this.actions.TakeOwnership(@"C:\Program Files\Some App");

            Assert.That(this.runner.Commands, Is.EqualTo((string[])
            [
                "cmd.exe|/c takeown /f \"C:\\Program Files\\Some App\" && icacls \"C:\\Program Files\\Some App\" /grant *S-1-5-32-544:F && pause",
            ]));
        }

        private static InstalledApp CreateApp(string modifyPath = "", string productCode = "")
        {
            return new InstalledApp(new AppEntry()) { Name = "App", ModifyPath = modifyPath, ProductCode = productCode };
        }
    }
}
