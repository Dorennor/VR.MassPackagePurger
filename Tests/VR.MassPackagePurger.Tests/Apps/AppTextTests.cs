using VR.MassPackagePurger.Apps;
using VR.MassPackagePurger.Models.Apps;
using VR.MassPackagePurger.Services.Filtering;
using VR.MassPackagePurger.ViewModels;
using VR.MassPackagePurger.ViewModels.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class AppTextTests
    {
        [TestCase("audacity", "A")]
        [TestCase("Єдність", "Є")]
        [TestCase("7-Zip", "#")]
        [TestCase(".NET Framework", "#")]
        [TestCase("{6EE02C78}", "#")]
        public void NamesWithoutALetterShareOneGroup(string name, string group)
        {
            Assert.That(AppGroupKeys.Get(new(new InstalledApp(new AppEntry()) { Name = name }), "Name"), Is.EqualTo(group));
        }

        [TestCase(null)]
        [TestCase(1024L)]
        public void OnlyAKnownSizeFollowsThePublisher(long? size)
        {
            var app = new AppItemViewModel(new(new AppEntry()) { Name = "App", Publisher = "Studio", SizeBytes = size });

            var expected = "Studio";

            if (size is not null)
                expected += " · " + SizeFormatter.Format(size);

            Assert.That(app.PublisherAndSize, Is.EqualTo(expected));
        }

        /// <summary>
        /// The size fields read what the list of units offers.
        /// </summary>
        [TestCase("en")]
        [TestCase("uk")]
        [TestCase("fr")]
        public void UnitsOfTheLanguageAreUnderstood(string code)
        {
            var before = Thread.CurrentThread.CurrentUICulture;
            Thread.CurrentThread.CurrentUICulture = new(code);

            try
            {
                var sizes = SizeFormatter.Units.Select(unit => Parse("1 " + unit));

                Assert.That(sizes, Is.EqualTo((long?[])[1, 1L << 10, 1L << 20, 1L << 30, 1L << 40]));
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = before;
            }
        }

        private static long? Parse(string text)
        {
            if (!SizeParser.TryParse(text, out var bytes))
                return null;

            return bytes;
        }
    }
}