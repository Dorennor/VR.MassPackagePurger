using System.Globalization;
using System.Resources;

using VR.MassPackagePurger.Leftovers;
using VR.MassPackagePurger.Leftovers.Scoring;
using VR.MassPackagePurger.ViewModels.Helpers;

namespace VR.MassPackagePurger.Tests.Services
{
    public class LeftoverTextsTests
    {
        private static readonly ResourceManager Resources = new("VR.MassPackagePurger.ViewModels.Resources.Strings", typeof(Loc).Assembly);

        private static IEnumerable<string> Keys =>
        [
            .. Enum.GetNames<LeftoverCategory>().Select(name => "Leftover_Cat_" + name),
            .. Enum.GetNames<ScoreReason>().Select(name => "Leftover_Reason_" + name),
        ];

        [TestCaseSource(nameof(Keys))]
        public void EveryCategoryAndReasonHasTexts(string key)
        {
            Assert.Multiple(() =>
            {
                Assert.That(Resources.GetResourceSet(CultureInfo.InvariantCulture, true, false)?.GetString(key), Is.Not.Null.And.Not.Empty);
                Assert.That(Resources.GetResourceSet(new CultureInfo("uk"), true, false)?.GetString(key), Is.Not.Null.And.Not.Empty);
            });
        }
    }
}
