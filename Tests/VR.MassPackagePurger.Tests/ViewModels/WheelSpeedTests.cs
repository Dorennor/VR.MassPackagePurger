using VR.MassPackagePurger.ViewModels.Main;

namespace VR.MassPackagePurger.Tests.ViewModels
{
    public class WheelSpeedTests
    {
        [TestCase(1000)]
        [TestCase(100)]
        [TestCase(50)]
        public void FingerScrollsOneNotchAtATime(int pause)
        {
            var speed = new WheelSpeed();

            Assert.That(Enumerable.Range(0, 20).Select(turn => speed.GetNotches(-120, turn * pause)), Is.All.EqualTo(1));
        }

        [Test]
        public void FreeWheelGetsFasterUpToALimit()
        {
            var speed = new WheelSpeed();
            var notches = Enumerable.Range(0, 200).Select(turn => speed.GetNotches(-120, turn * 5)).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(notches, Is.Ordered);
                Assert.That(notches[0], Is.EqualTo(1));
                Assert.That(notches[^1], Is.EqualTo(4));
            });
        }

        [Test]
        public void SeveralNotchesInOneMessageAllCount()
        {
            Assert.That(new WheelSpeed().GetNotches(360, 0), Is.EqualTo(-3));
        }

        [Test]
        public void TurningBackStartsSlowly()
        {
            var speed = new WheelSpeed();

            foreach (var turn in Enumerable.Range(0, 100))
                speed.GetNotches(-120, turn * 5);

            Assert.That(speed.GetNotches(120, 505), Is.EqualTo(-1));
        }

        [Test]
        public void TheClockMayWrapAround()
        {
            var speed = new WheelSpeed();
            speed.GetNotches(-120, int.MaxValue);

            Assert.That(speed.GetNotches(-120, int.MinValue + 1000), Is.EqualTo(1));
        }
    }
}
