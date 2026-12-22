using VR.MassPackagePurger.Common.Commands;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    /// <summary>
    /// Every uninstall, modify and helper command is taken apart here before it runs.
    /// </summary>
    public class ProgramCommandTests
    {
        [TestCase(@"""C:\Program Files\App\unins000.exe""", @"C:\Program Files\App\unins000.exe", "")]
        [TestCase(@"""C:\Program Files\App\unins000.exe"" /SILENT", @"C:\Program Files\App\unins000.exe", "/SILENT")]
        [TestCase(@"C:\Program Files\App\uninstall.exe", @"C:\Program Files\App\uninstall.exe", "")]
        [TestCase(@"C:\Program Files\App\uninstall.exe /S", @"C:\Program Files\App\uninstall.exe", "/S")]
        [TestCase(@"MsiExec.exe /X{A5DFFAED-47E1-4864-9165-E3DC908646FA}", "MsiExec.exe", "/X{A5DFFAED-47E1-4864-9165-E3DC908646FA}")]
        [TestCase(@"rundll32.exe C:\Windows\x.dll,Run", "rundll32.exe", @"C:\Windows\x.dll,Run")]
        [TestCase(@"C:\test.dir thing\program.exe,0", @"C:\test.dir thing\program.exe", ",0")]
        [TestCase(@"C:\App v1.2\remove.exe -a ""x y""", @"C:\App v1.2\remove.exe", @"-a ""x y""")]
        [TestCase(@"C:\Tools\remove /all", @"C:\Tools\remove", "/all")]
        [TestCase(@"C:\Contoso", @"C:\Contoso", "")]
        [TestCase(@"""C:\App Dir\setup.exe"" --uninstall --msedge-beta", @"C:\App Dir\setup.exe", "--uninstall --msedge-beta")]
        public void SplitsFileNameAndArguments(string command, string fileName, string arguments)
        {
            var result = ProgramCommand.Parse(command);

            Assert.Multiple(() =>
            {
                Assert.That(result.FileName, Is.EqualTo(fileName));
                Assert.That(result.Arguments, Is.EqualTo(arguments));
            });
        }

        [Test]
        public void EmptyCommandIsRejected()
        {
            Assert.Throws<ArgumentException>(() => ProgramCommand.Parse("   "));
        }

        [Test]
        public void MissingClosingQuoteIsRejected()
        {
            Assert.Throws<FormatException>(() => ProgramCommand.Parse(@"""C:\App\unins000.exe /S"));
        }

        [Test]
        public void TryParseReportsFailureInsteadOfThrowing()
        {
            var parsed = ProgramCommand.TryParse(@"""C:\App\unins000.exe /S", out var result);

            Assert.Multiple(() =>
            {
                Assert.That(parsed, Is.False);
                Assert.That(result, Is.Null);
            });
        }

        [Test]
        public void CommandLineQuotesTheFileName()
        {
            var command = new ProgramCommand(@"C:\App Dir\uninstall.exe", "/S");

            Assert.That(command.ToString(), Is.EqualTo(@"""C:\App Dir\uninstall.exe"" /S"));
        }
    }
}
