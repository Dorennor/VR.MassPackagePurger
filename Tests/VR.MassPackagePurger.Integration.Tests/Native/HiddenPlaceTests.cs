using System.Drawing;

using VR.MassPackagePurger.Native.Screens;

namespace VR.MassPackagePurger.Integration.Tests.Native
{
    public class HiddenPlaceTests
    {
        private static readonly Size Window = new(500, 400);
        private static readonly ScreenArea Main = Create(0, 0, 1920, 1080);

        [Test]
        public void OnePixelStaysOnASingleMonitor()
        {
            Assert.That(HiddenPlace.Find(Window, [Main]), Is.EqualTo(new Point(1919, 1079)));
        }

        /// <summary>
        /// The laptop's screen is to the right and reaches lower: a window behind the right corner was seen there.
        /// </summary>
        [Test]
        public void NothingShowsOnTheMonitorNextToIt()
        {
            Assert.That(HiddenPlace.Find(Window, [Main, Create(1920, -251, 2560, 1600)]), Is.EqualTo(new Point(-499, 1079)));
        }

        [Test]
        public void AFreeCornerOfAnotherMonitorIsTaken()
        {
            ScreenArea[] screens = [Main, Create(1920, 0, 1920, 2000), Create(-1920, 0, 1920, 2000), Create(0, 1080, 1920, 1080)];

            Assert.That(HiddenPlace.Find(Window, screens), Is.EqualTo(new Point(3839, 1999)));
        }

        private static ScreenArea Create(int x, int y, int width, int height)
        {
            return new(new(x, y, width, height), new(x, y, width, height - 48));
        }
    }
}
