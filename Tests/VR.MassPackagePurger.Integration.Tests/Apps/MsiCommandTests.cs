using VR.MassPackagePurger.Apps;

namespace VR.MassPackagePurger.Integration.Tests.Apps
{
    public class MsiCommandTests
    {
        private static readonly Guid ProductCode = new("12345678-90ab-cdef-1234-567890abcdef");

        [Test]
        public void CommandsNameTheProduct()
        {
            Assert.Multiple(() =>
            {
                Assert.That(MsiCommands.GetUninstall(ProductCode), Is.EqualTo("MsiExec.exe /X{12345678-90ab-cdef-1234-567890abcdef}"));
                Assert.That(MsiCommands.GetQuietUninstall(ProductCode),
                    Is.EqualTo("MsiExec.exe /qb /X{12345678-90ab-cdef-1234-567890abcdef} REBOOT=ReallySuppress /norestart"));
                Assert.That(MsiCommands.GetModify(ProductCode), Is.EqualTo("MsiExec.exe /I{12345678-90ab-cdef-1234-567890abcdef}"));
            });
        }
    }
}
