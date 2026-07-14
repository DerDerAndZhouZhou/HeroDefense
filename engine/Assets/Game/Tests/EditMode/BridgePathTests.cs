using System;
using GuardBridge.Core.Pathing;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class BridgePathTests
    {
        [Test]
        public void ProjectilesShareRoadBeforeSplitAndBranchAfterSplit()
        {
            var path = new BridgePath(0.55d, -0.5d, 0.5d);

            Assert.That(
                path.ResolveProjectileSegment(0.54d, -0.8d),
                Is.EqualTo(BridgeSegment.SharedApproach));
            Assert.That(
                path.ResolveProjectileSegment(0.55d, -0.01d),
                Is.EqualTo(BridgeSegment.LeftBranch));
            Assert.That(
                path.ResolveProjectileSegment(0.55d, 0.01d),
                Is.EqualTo(BridgeSegment.RightBranch));
        }

        [Test]
        public void PlayerMovementNeverRotatesShotDirection()
        {
            var path = new BridgePath(0.55d, -0.5d, 0.5d);

            Assert.That(path.ForwardShotDirection.X, Is.EqualTo(0d));
            Assert.That(path.ForwardShotDirection.Y, Is.EqualTo(1d));
            Assert.That(path.ResolveEnemyTargetX(0.80d, -0.75d), Is.EqualTo(0.5d));
            Assert.That(path.ResolveEnemyTargetX(0.40d, -0.75d), Is.EqualTo(-0.75d));
        }

        [Test]
        public void BridgePath_RejectsInvalidGeometryAndProgress()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BridgePath(0d, -0.5d, 0.5d));
            Assert.Throws<ArgumentException>(() =>
                new BridgePath(0.55d, 0.5d, -0.5d));

            var path = new BridgePath(0.55d, -0.5d, 0.5d);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                path.ResolveProjectileSegment(1.01d, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                path.ResolveEnemyTargetX(-0.01d, 0d));
        }
    }
}
