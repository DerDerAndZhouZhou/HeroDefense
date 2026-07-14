using System;
using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class ProjectilePoolTests
    {
        [Test]
        public void StepAll_MovesOnlyForwardAndReusesReleasedObjectWithNewId()
        {
            var pool = new ProjectilePool(2);
            var first = pool.Spawn(-0.25d, 0.10d, 0.40d, 12);

            pool.StepAll(0.50d, 1.0d);

            Assert.That(first.X, Is.EqualTo(-0.25d));
            Assert.That(first.Progress, Is.EqualTo(0.30d).Within(0.000001d));
            var firstId = first.Id;
            pool.Release(first);
            var reused = pool.Spawn(0.25d, 0.0d, 0.50d, 8);
            Assert.That(reused, Is.SameAs(first));
            Assert.That(reused.Id, Is.Not.EqualTo(firstId));
            Assert.That(reused.X, Is.EqualTo(0.25d));
        }

        [Test]
        public void Pool_EnforcesCapacityAndAutomaticallyReleasesExpiredProjectiles()
        {
            var pool = new ProjectilePool(1);
            var projectile = pool.Spawn(0d, 0.9d, 0.5d, 10);

            Assert.That(pool.Spawn(0d, 0d, 0.5d, 10), Is.Null);
            pool.StepAll(0.3d, 1.0d);

            Assert.That(projectile.IsActive, Is.False);
            Assert.That(pool.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void Pool_RejectsInvalidConfigurationAndForeignRelease()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ProjectilePool(0));
            var firstPool = new ProjectilePool(1);
            var secondPool = new ProjectilePool(1);
            var foreign = secondPool.Spawn(0d, 0d, 1d, 1);
            Assert.Throws<ArgumentException>(() => firstPool.Release(foreign));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                firstPool.Spawn(0d, 0d, 0d, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                firstPool.Spawn(0d, 0d, 1d, 0));
        }
    }
}
