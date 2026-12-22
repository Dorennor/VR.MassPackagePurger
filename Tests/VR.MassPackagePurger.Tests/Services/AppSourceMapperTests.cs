using UninstallTools;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Enums;
using VR.MassPackagePurger.Services.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class AppSourceMapperTests
    {
        [TestCase(UninstallerType.Steam, false, true, null, ExpectedResult = AppSource.Steam)]
        [TestCase(UninstallerType.StoreApp, false, false, null, ExpectedResult = AppSource.Store)]
        [TestCase(UninstallerType.PowerShell, false, false, "powershell scoop uninstall git", ExpectedResult = AppSource.Scoop)]
        [TestCase(UninstallerType.PowerShell, false, false, "powershell -File remove.ps1", ExpectedResult = AppSource.Script)]
        [TestCase(UninstallerType.Msiexec, false, true, null, ExpectedResult = AppSource.Msi)]
        [TestCase(UninstallerType.Nsis, false, true, null, ExpectedResult = AppSource.Registry)]
        [TestCase(UninstallerType.SimpleDelete, true, false, null, ExpectedResult = AppSource.Orphan)]
        [TestCase(UninstallerType.Unknown, false, false, null, ExpectedResult = AppSource.Unknown)]
        public AppSource MapsKinds(UninstallerType kind, bool isOrphaned, bool isRegistered, string? uninstallString)
        {
            return AppSourceMapper.Map(kind, isOrphaned, isRegistered, uninstallString);
        }
    }
}