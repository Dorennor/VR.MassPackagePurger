using VR.MassPackagePurger.Common.Helpers;

namespace VR.MassPackagePurger.Integration.Tests.Common
{
    /// <summary>
    /// The uninstall commands the scan writes, and the older spellings in exported lists. Only parsed, never run.
    /// </summary>
    public class HelperCommandTests
    {
        [TestCase("440", false, "uninstall", "440")]
        [TestCase("440", true, "uninstall", "/silent", "440")]
        [TestCase("440", true, "U", "440", "/S")]
        [TestCase("Contoso.App_1.0_x64__abc", false, "/uninstall", "Contoso.App_1.0_x64__abc")]
        public void Uninstall(string id, bool isQuiet, params string[] args)
        {
            Assert.That(HelperCommand.Parse(args), Is.EqualTo(new HelperCommand(id, isQuiet)));
        }

        [TestCase]
        [TestCase("440")]
        [TestCase("list")]
        [TestCase("uninstall")]
        [TestCase("uninstall", "/silent")]
        [TestCase("uninstall", "1", "2")]
        public void MistakesAreFormatErrors(params string[] args)
        {
            Assert.Throws<FormatException>(() => HelperCommand.Parse(args));
        }
    }
}
