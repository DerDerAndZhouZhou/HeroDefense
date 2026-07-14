using System;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Pathing;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class BuffGateControllerTests
    {
        [Test]
        public void GatePending_PausesSpawningAndWaitsForNaturalClear()
        {
            var gate = new BuffGateController(new BuffGateConfig(2, 5));

            gate.RequestGateEvent(3);

            Assert.That(gate.State, Is.EqualTo(BuffGateState.GatePending));
            Assert.That(gate.CanSpawnEnemies, Is.False);
            Assert.That(gate.AliveEnemyCount, Is.EqualTo(3));
            gate.ReportAliveEnemyCount(1);
            Assert.That(gate.State, Is.EqualTo(BuffGateState.GatePending));
            gate.ReportAliveEnemyCount(0);
            Assert.That(gate.State, Is.EqualTo(BuffGateState.GateApproaching));
        }

        [Test]
        public void Charging_AbsorbsEveryProjectileButClampsValueAndAppliesOnlyOnRight()
        {
            var gate = new BuffGateController(new BuffGateConfig(2, 4));
            gate.RequestGateEvent(0);
            gate.BeginCharging();
            var pool = new ProjectilePool(1);

            for (var index = 0; index < 3; index++)
            {
                var projectile = pool.Spawn(0.5d, 0.6d, 1d, 99);
                Assert.That(gate.TryAbsorb(projectile), Is.True);
                Assert.That(projectile.IsActive, Is.False);
            }

            Assert.That(gate.CurrentValue, Is.EqualTo(4));
            Assert.That(pool.ActiveCount, Is.EqualTo(0));
            gate.ReachCrossingLine(BridgeSegment.RightBranch);
            Assert.That(gate.State, Is.EqualTo(BuffGateState.GateResolved));
            Assert.That(gate.Resolution, Is.EqualTo(GateResolution.Applied));
            Assert.That(gate.AppliedValue, Is.EqualTo(4));
        }

        [Test]
        public void CrossingOnLeft_MissesGateAndAppliesZeroThenRestoresSpawning()
        {
            var gate = new BuffGateController(new BuffGateConfig(1, 9));
            gate.RequestGateEvent(0);
            gate.BeginCharging();

            gate.ReachCrossingLine(BridgeSegment.LeftBranch);

            Assert.That(gate.Resolution, Is.EqualTo(GateResolution.Missed));
            Assert.That(gate.AppliedValue, Is.EqualTo(0));
            Assert.That(gate.CanSpawnEnemies, Is.False);
            gate.CompleteResolution();
            Assert.That(gate.State, Is.EqualTo(BuffGateState.EnemyActive));
            Assert.That(gate.CanSpawnEnemies, Is.True);
        }

        [Test]
        public void Gate_RejectsInvalidTransitionsAndInactiveProjectiles()
        {
            var gate = new BuffGateController(new BuffGateConfig(0, 3));
            var pool = new ProjectilePool(1);
            var projectile = pool.Spawn(0.5d, 0.2d, 1d, 1);

            Assert.That(gate.TryAbsorb(projectile), Is.False);
            Assert.That(projectile.IsActive, Is.True);
            Assert.Throws<InvalidOperationException>(() => gate.ReportAliveEnemyCount(0));
            Assert.Throws<InvalidOperationException>(() => gate.BeginCharging());
            Assert.Throws<InvalidOperationException>(() => gate.CompleteResolution());
            gate.RequestGateEvent(0);
            gate.BeginCharging();
            Assert.Throws<ArgumentException>(() =>
                gate.ReachCrossingLine(BridgeSegment.SharedApproach));
        }

        [Test]
        public void Config_RequiresAnOrderedNonNegativeRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BuffGateConfig(-1, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BuffGateConfig(5, 4));
            Assert.That(new BuffGateConfig(2, 2).HitIncrement, Is.EqualTo(1));
        }
    }
}
