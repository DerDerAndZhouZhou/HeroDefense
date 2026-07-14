using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class AutoFireControllerTests
    {
        [Test]
        public void FiresImmediatelyInCenteredColumnsAndOldShotsDoNotFollowPlayer()
        {
            var pool = new ProjectilePool(12);
            var fire = new AutoFireController(pool, Config(2d, 3));

            var firstVolley = fire.Step(0d, -0.3d);

            Assert.That(firstVolley.Count, Is.EqualTo(3));
            Assert.That(firstVolley[0].X, Is.EqualTo(-0.5d).Within(0.000001d));
            Assert.That(firstVolley[1].X, Is.EqualTo(-0.3d).Within(0.000001d));
            Assert.That(firstVolley[2].X, Is.EqualTo(-0.1d).Within(0.000001d));
            var originalX = firstVolley[1].X;
            pool.StepAll(0.2d, 1d);
            var secondVolley = fire.Step(0.5d, 0.4d);
            Assert.That(secondVolley.Count, Is.EqualTo(3));
            Assert.That(secondVolley[1].X, Is.EqualTo(0.4d).Within(0.000001d));
            Assert.That(firstVolley[1].X, Is.EqualTo(originalX));
        }

        [Test]
        public void RespectsFireIntervalAndDropsOnlyShotsThatExceedPoolCapacity()
        {
            var pool = new ProjectilePool(4);
            var fire = new AutoFireController(pool, Config(2d, 3));

            Assert.That(fire.Step(0d, 0d).Count, Is.EqualTo(3));
            Assert.That(fire.Step(0.49d, 0d), Is.Empty);
            Assert.That(fire.Step(0.01d, 0d).Count, Is.EqualTo(1));
            Assert.That(pool.ActiveCount, Is.EqualTo(4));
        }

        private static AutoFireConfig Config(double fireRate, int projectileCount)
        {
            return new AutoFireConfig(
                fireRate,
                projectileCount,
                0.2d,
                0.05d,
                0.8d,
                10);
        }
    }
}

