using VR.MassPackagePurger.Services.Filtering;

namespace VR.MassPackagePurger.Tests.Filtering
{
    public class SizeScaleTests
    {
        private const long Mb = 1024 * 1024;

        [Test]
        public void EndsMeanNoBound()
        {
            Assert.Multiple(() =>
            {
                Assert.That(SizeScale.ToMinBytes(0), Is.Null);
                Assert.That(SizeScale.ToMaxBytes(SizeScale.MaxPosition), Is.Null);
            });
        }

        [TestCase(100L * Mb)]
        [TestCase(1024L * Mb)]
        [TestCase(10L * 1024 * Mb)]
        public void PresetSizesRoundTrip(long bytes)
        {
            var position = SizeScale.ToPosition(bytes, 0);
            var back = SizeScale.ToMinBytes(position);

            // One slider step is a factor of 2^(1/10) ≈ 7 %.
            Assert.That(back, Is.EqualTo(bytes).Within(8).Percent);
        }

        [Test]
        public void OneGigabyteIsPositionOneHundred()
        {
            Assert.That(SizeScale.ToPosition(1024L * Mb, 0), Is.EqualTo(100));
        }
    }
}