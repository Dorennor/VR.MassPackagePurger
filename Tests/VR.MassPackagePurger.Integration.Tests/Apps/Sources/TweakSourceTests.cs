using Microsoft.Extensions.Logging.Abstractions;

using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Apps.Sources.Tweaks;
using VR.MassPackagePurger.Helpers.Script;
using VR.MassPackagePurger.Integration.Tests.Helpers.Script;

namespace VR.MassPackagePurger.Integration.Tests.Apps.Sources
{
    public class TweakSourceTests
    {
        [Test]
        public void OnlyWhatIsOnAndCanBeChecked()
        {
            Tweak[] tweaks =
            [
                new("Tweak-On", "On", "Contoso", _ => true, (_, _) => { }),
                new("Tweak-Off", "Off", "Contoso", _ => false, (_, _) => { }),
                new("Tweak-Broken", "Broken", "Contoso", _ => throw new InvalidOperationException(), (_, _) => { }),
            ];

            var app = new TweakSource(new FakeTweakRegistry(), tweaks, new HelperPrograms(@"C:\Mpp"), NullLogger<TweakSource>.Instance).Read().Single();

            Assert.Multiple(() =>
            {
                Assert.That(app.DisplayName, Is.EqualTo("On"));
                Assert.That(app.RatingId, Is.EqualTo("Tweak-On"));
                Assert.That(app.QuietUninstallString, Is.EqualTo("\"C:\\Mpp\\ScriptHelper.exe\" uninstall Tweak-On"));
            });
        }
    }
}
