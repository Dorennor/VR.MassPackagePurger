using VR.MassPackagePurger.Services.Apps;

namespace VR.MassPackagePurger.Tests.Apps
{
    public class TreemapLayoutTests
    {
        [Test]
        public void AreasFollowTheValuesAndFillTheSpace()
        {
            double[] values = [6, 6, 4, 3, 2, 2, 1];
            var tiles = TreemapLayout.Compute(values, 600, 400);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tiles, Has.Count.EqualTo(values.Length));
                Assert.That(tiles.Sum(tile => tile.Width * tile.Height), Is.EqualTo(600 * 400).Within(0.01));

                foreach (var tile in tiles)
                {
                    Assert.That(tile.Width * tile.Height, Is.EqualTo(values[tile.Index] / values.Sum() * 600 * 400).Within(0.01));
                    Assert.That(tile.X + tile.Width, Is.LessThanOrEqualTo(600.001));
                    Assert.That(tile.Y + tile.Height, Is.LessThanOrEqualTo(400.001));
                }
            }
        }

        [Test]
        public void ZeroValuesAndEmptySpaceGiveNoTiles()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(TreemapLayout.Compute([0, 5, -1], 100, 100).Select(tile => tile.Index), Is.EqualTo((int[])[1]));
                Assert.That(TreemapLayout.Compute([1, 2], 0, 100), Is.Empty);
            }
        }

        [Test]
        public void TilesDoNotOverlap()
        {
            var tiles = TreemapLayout.Compute([50, 30, 10, 5, 3, 1, 1], 300, 200);

            for (var i = 0; i < tiles.Count; i++)
            {
                for (var j = i + 1; j < tiles.Count; j++)
                {
                    var a = tiles[i];
                    var b = tiles[j];
                    var overlapX = Math.Min(a.X + a.Width, b.X + b.Width) - Math.Max(a.X, b.X);
                    var overlapY = Math.Min(a.Y + a.Height, b.Y + b.Height) - Math.Max(a.Y, b.Y);

                    Assert.That(overlapX <= 0.001 || overlapY <= 0.001, Is.True, $"tiles {a.Index} and {b.Index} overlap");
                }
            }
        }
    }
}