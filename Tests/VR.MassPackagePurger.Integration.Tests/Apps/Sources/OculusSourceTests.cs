using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.Oculus;
using VR.MassPackagePurger.Integration.Tests.Helpers.Oculus;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class OculusSourceTests
    {
        [Test]
        public void NameComesFromTheIdWhenTheProgramHasNone()
        {
            var library = Directory.CreateTempSubdirectory("MppOculusSource_").FullName;

            try
            {
                var folder = Directory.CreateDirectory(Path.Combine(library, "Software", "contoso-space-game")).FullName;
                var program = Path.Combine(folder, "Game.exe");
                File.WriteAllText(program, "MZ");
                Directory.CreateDirectory(Path.Combine(library, "Manifests"));
                File.WriteAllText(
                    Path.Combine(library, "Manifests", "contoso-space-game.json"),
                    """{ "canonicalName": "contoso-space-game", "version": "1.2.3", "isCore": true, "launchFile": "Game.exe" }""");
                var environment = new FakeOculusEnvironment();
                environment.LibraryPaths.Add(library);

                var app = new OculusSource(environment, new HelperPrograms(@"C:\Mpp"), NullLogger<OculusSource>.Instance).Read().Single();

                Assert.Multiple(() =>
                {
                    Assert.That(app.DisplayName, Is.EqualTo("Contoso Space Game"));
                    Assert.That(app.DisplayVersion, Is.EqualTo("1.2.3"));
                    Assert.That(app.IsProtected, Is.True);
                    Assert.That(app.DisplayIcon, Is.EqualTo(program).IgnoreCase);
                    Assert.That(app.UninstallString, Is.EqualTo("\"C:\\Mpp\\OculusHelper.exe\" /uninstall contoso-space-game"));
                });
            }
            finally
            {
                Directory.Delete(library, true);
            }
        }
    }
}
