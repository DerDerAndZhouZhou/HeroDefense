using System;
using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class PlayerLateralControllerTests
    {
        [Test]
        public void ClickedSideMovesSmoothlyWithoutOvershootOrRotation()
        {
            var player = new PlayerLateralController(
                new PlayerLateralConfig(-0.6d, 0.6d, 1.0d),
                0d);

            player.SelectSide(PlayerSide.Right);
            player.Step(0.25d);
            Assert.That(player.CurrentX, Is.EqualTo(0.25d).Within(0.000001d));
            Assert.That(player.TargetX, Is.EqualTo(0.6d));
            Assert.That(player.ForwardDirection.X, Is.EqualTo(0d));
            Assert.That(player.ForwardDirection.Y, Is.EqualTo(1d));
            player.Step(1d);
            Assert.That(player.CurrentX, Is.EqualTo(0.6d));

            player.SelectSide(PlayerSide.Left);
            player.Step(0.1d);
            Assert.That(player.CurrentX, Is.EqualTo(0.5d).Within(0.000001d));
        }

        [Test]
        public void AutoFireUsesCurrentMovementPositionAndOldProjectileStaysFixed()
        {
            var player = new PlayerLateralController(
                new PlayerLateralConfig(-0.6d, 0.6d, 1.0d),
                0d);
            var pool = new ProjectilePool(4);
            var fire = new AutoFireController(
                pool,
                new AutoFireConfig(2d, 1, 0d, 0.05d, 1d, 10));
            player.SelectSide(PlayerSide.Right);
            player.Step(0.2d);
            var projectile = fire.Step(0d, player.CurrentX)[0];

            player.SelectSide(PlayerSide.Left);
            player.Step(0.4d);

            Assert.That(projectile.X, Is.EqualTo(0.2d).Within(0.000001d));
            Assert.That(player.CurrentX, Is.EqualTo(-0.2d).Within(0.000001d));
        }

        [Test]
        public void ConfigurationRejectsInvalidBoundsSpeedAndStartPosition()
        {
            Assert.Throws<ArgumentException>(() =>
                new PlayerLateralConfig(0.5d, -0.5d, 1d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PlayerLateralConfig(-0.5d, 0.5d, 0d));
            var config = new PlayerLateralConfig(-0.5d, 0.5d, 1d);
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PlayerLateralController(config, 0.6d));
        }
    }
}
