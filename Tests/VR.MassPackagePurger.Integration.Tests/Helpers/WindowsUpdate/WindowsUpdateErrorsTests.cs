using VR.MassPackagePurger.Helpers.WindowsUpdate;

namespace VR.MassPackagePurger.Integration.Tests.Helpers.WindowsUpdate
{
    public class WindowsUpdateErrorsTests
    {
        [Test]
        public void KnownErrorIsDescribed()
        {
            Assert.That(WindowsUpdateErrors.Describe(0x240005), Does.StartWith("WU_S_REBOOT_REQUIRED - "));
        }

        [Test]
        public void UnknownErrorIsDescribedInsteadOfThrowing()
        {
            Assert.That(WindowsUpdateErrors.Describe(0x12345678), Is.EqualTo("Unknown HRESULT code: 0x12345678."));
        }
    }
}
