using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Integration.Tests.Uninstall
{
    public class ProcessWatchTests
    {
        [TestCase(@"""C:\Apps\Studio\clean.exe"" /x", true)]
        [TestCase(@"cmd /c rd ""c:\apps\studio""", true)]
        [TestCase(@"cmd /c rd C:\Apps\Studio", true)]
        [TestCase(@"""C:\Apps\Studio Two\app.exe""", false)]
        [TestCase(@"""C:\Apps\Studio Two\app.exe"" ""C:\Apps\Studio\x""", true)]
        [TestCase("", false)]
        public void FolderInACommandLine(string commandLine, bool expected)
        {
            Assert.That(ProcessWatch.NamesFolder(commandLine, @"C:\Apps\Studio"), Is.EqualTo(expected));
        }
    }
}
