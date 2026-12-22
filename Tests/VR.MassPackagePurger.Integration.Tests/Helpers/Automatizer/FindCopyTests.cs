using System.Diagnostics;

using VR.MassPackagePurger.Helpers.Automatizer;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.Automatizer
{
    public class FindCopyTests
    {
        /// <summary>
        /// As NSIS does it: the uninstaller starts its copy and ends.
        /// </summary>
        [Test]
        public void ChildOfAnEndedLauncher_IsFound()
        {
            var folder = Directory.CreateTempSubdirectory("MppFindCopy");
            var program = Path.Combine(folder.FullName, "Un_A.exe");
            File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), program);

            using var launcher = Start($"/c start \"\" /b \"{program}\" -n 30 127.0.0.1");
            launcher.WaitForExit();
            using var copy = WindowAutomation.FindCopy(launcher);

            try
            {
                Assert.That(copy?.ProcessName, Is.EqualTo("Un_A"));
            }
            finally
            {
                copy?.Kill();
                copy?.WaitForExit();
                folder.Delete(true);
            }
        }

        [Test]
        public void LauncherWithoutCopy_FindsNothing()
        {
            using var launcher = Start("/c exit");
            launcher.WaitForExit();

            Assert.That(WindowAutomation.FindCopy(launcher), Is.Null);
        }

        private static Process Start(string arguments)
        {
            return Process.Start(new ProcessStartInfo("cmd.exe", arguments) { CreateNoWindow = true })!;
        }
    }
}
