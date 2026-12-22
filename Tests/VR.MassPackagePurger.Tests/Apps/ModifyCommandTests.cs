using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class ModifyCommandTests
    {
        [TestCase("MsiExec.exe /X{0D1D8E24-3A50-4467-954D-4F46BE228C5A}", "MsiExec.exe /I{0D1D8E24-3A50-4467-954D-4F46BE228C5A}")]
        [TestCase("\"C:\\Windows\\System32\\msiexec.exe\" /x {GUID}", "\"C:\\Windows\\System32\\msiexec.exe\" /I {GUID}")]
        [TestCase("MsiExec.exe /I{GUID}", "MsiExec.exe /I{GUID}")]
        [TestCase("\"C:\\Setup\\setup.exe\" modify --installPath \"D:\\VS\" /x", "\"C:\\Setup\\setup.exe\" modify --installPath \"D:\\VS\" /x")]
        [TestCase(null, "")]
        public void MsiUninstallBecomesMaintenance(string? command, string expected)
        {
            Assert.That(ModifyCommand.Normalize(command), Is.EqualTo(expected));
        }
    }
}