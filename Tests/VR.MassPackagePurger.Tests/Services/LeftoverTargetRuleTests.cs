using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Services.Helpers;
using VR.MassPackagePurger.Uninstall;

namespace VR.MassPackagePurger.Tests.Services
{
    public class LeftoverTargetRuleTests
    {
        [TestCase(UninstallState.Completed, true, true, ExpectedResult = true)]
        [TestCase(UninstallState.Invalid, true, true, ExpectedResult = true)]
        [TestCase(UninstallState.Protected, false, false, ExpectedResult = false)]
        // A cancelled or hung Steam uninstall that still removed the game: searched (BCU skipped it).
        [TestCase(UninstallState.Skipped, false, false, ExpectedResult = true)]
        [TestCase(UninstallState.Failed, false, false, ExpectedResult = true)]
        // Still installed: not searched.
        [TestCase(UninstallState.Skipped, true, false, ExpectedResult = false)]
        [TestCase(UninstallState.Failed, false, true, ExpectedResult = false)]
        [TestCase(UninstallState.Waiting, true, true, ExpectedResult = false)]
        public bool DecidesByFacts(UninstallState state, bool registryKeyExists, bool installFolderHasFiles)
        {
            return LeftoverTargetRule.ShouldSearch(state, registryKeyExists, installFolderHasFiles);
        }
    }
}