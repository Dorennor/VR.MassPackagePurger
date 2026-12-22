using VR.MassPackagePurger.Helpers.Automatizer;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Automatizer
{
    public class AutomationCommandLineTests
    {
        private static readonly string ExistingFile = Path.Combine(Environment.SystemDirectory, "notepad.exe");

        [Test]
        public void Parse_Daemon()
        {
            var parsed = Parse("/d");

            Assert.That(parsed.IsDaemon, Is.True);
            Assert.That(parsed.Error, Is.Empty);
        }

        [Test]
        public void Parse_KillAndCommand()
        {
            var parsed = Parse("Nsis", "/K", ExistingFile, "/x");

            Assert.That(parsed.KillOnFail, Is.True);
            Assert.That(parsed.Target, Is.EqualTo(ExistingFile + " /x"));
            Assert.That(parsed.Error, Is.Empty);
        }

        [TestCase("Automation_BadArguments")]
        [TestCase("Automation_BadArguments", "Nsis")]
        [TestCase("Automation_NotSupported", "InnoSetup", "a.exe")]
        [TestCase("Automation_NotFound", "Nsis", @"C:\no such folder\uninstall.exe")]
        [TestCase("Automation_NotFound", "Nsis", "/K")]
        public void Parse_WrongArguments_SaysWhy(string error, params string[] args)
        {
            Assert.That(Parse(args).Error, Is.EqualTo(error));
        }

        private static AutomationCommandLine Parse(params string[] args)
        {
            return AutomationCommandLine.Parse(args, new KeyTexts());
        }
    }
}
