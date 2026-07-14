using System;
using System.Collections.Generic;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class LaneAttackSystemTests
    {
        [Test]
        public void DynamicRunContext_IsReadForEveryEmittedVolleyAndHealthChange()
        {
            var context = RunContext.CreateDefault();
            var effects = BuffEffectPipeline.CreateDefault(context);
            var layout = BranchSlotLayout.CreateEightSlots();
            var obstacles = new ObstacleQueueController(
                new[] { new ObstacleDefinition("rock", 100, "reward") }, 1d);
            var enemies = new EnemyFormationController(0.55d, 8);
            var gate = new BuffGateController(new BuffGateConfig(0, 10));
            var system = new LaneAttackSystem(
                layout, obstacles, enemies, gate, context);

            var before = system.Emit(0d, CombatBranch.Left, 1);
            system.Resolve(before);
            effects.Apply("attack_x2", 1);
            effects.Apply("penetration_plus", 2);
            var after = system.Emit(1d, CombatBranch.Left, 1);
            system.Resolve(after);

            Assert.That(before.Damage, Is.EqualTo(18));
            Assert.That(before.Penetration, Is.Zero);
            Assert.That(after.Damage, Is.EqualTo(36));
            Assert.That(after.Penetration, Is.EqualTo(2));
            Assert.That(obstacles.Front.CurrentHealth, Is.EqualTo(46));
        }

        [Test]
        public void CreateEightSlots_MatchesProductionWaveCoordinatesOneToOne()
        {
            var layout = BranchSlotLayout.CreateEightSlots();
            var productionRow = ShanhaijingWaveFactory.CreateRow(
                "production-layout",
                0.60d,
                Fixture.EnemyHealth,
                123);

            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(layout.Coordinates[slot],
                    Is.EqualTo(productionRow[slot].X).Within(0.000001d));
            }
        }

        [Test]
        public void Volley_CapturesSelectedBranch_AndSideSwitchDoesNotRetargetOldVolley()
        {
            var fixture = new Fixture();

            var left = fixture.Emit(CombatBranch.Left);
            var right = fixture.Emit(CombatBranch.Right);

            Assert.That(left.Branch, Is.EqualTo(CombatBranch.Left));
            Assert.That(left.ForwardX, Is.EqualTo(-0.46d).Within(0.000001d));
            Assert.That(right.Branch, Is.EqualTo(CombatBranch.Right));
            Assert.That(right.ForwardX, Is.EqualTo(0.46d).Within(0.000001d));
            Assert.That(left.Branch, Is.EqualTo(CombatBranch.Left));
            Assert.That(left.ForwardX, Is.EqualTo(-0.46d).Within(0.000001d));
        }

        [Test]
        public void RightVolley_HitsNearestEnemyInEveryOccupiedSlot_ButNeverLeftObstacle()
        {
            var fixture = new Fixture();
            fixture.SpawnRow("front", 0.60d);
            fixture.SpawnRow("back", 0.80d);
            var obstacleHealth = fixture.Obstacles.Front.CurrentHealth;

            var result = fixture.System.Resolve(fixture.Emit(CombatBranch.Right));

            Assert.That(result.DamagedTargetCount, Is.EqualTo(8));
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(fixture.Enemies.FindEnemy("front-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth - Fixture.Damage));
                Assert.That(fixture.Enemies.FindEnemy("back-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth));
            }

            Assert.That(fixture.Obstacles.Front.CurrentHealth, Is.EqualTo(obstacleHealth));
        }

        [Test]
        public void RightVolley_ProductionFrontRowHitsAllEightFactoryEnemies()
        {
            var fixture = new Fixture();
            var productionRow = ShanhaijingWaveFactory.CreateRow(
                "production-front",
                0.60d,
                Fixture.EnemyHealth,
                456);
            fixture.Enemies.SpawnNormalRow(productionRow);

            var result = fixture.System.Resolve(fixture.Emit(CombatBranch.Right));

            Assert.That(result.DamagedTargetCount, Is.EqualTo(8));
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(fixture.Enemies.FindEnemy("production-front-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth - Fixture.Damage));
            }
        }

        [Test]
        public void LeftVolley_HitsFrontObstacleOnce_AndNeverRightEnemies()
        {
            var fixture = new Fixture();
            fixture.SpawnRow("right", 0.60d);

            var result = fixture.System.Resolve(fixture.Emit(CombatBranch.Left));

            Assert.That(result.DamagedTargetCount, Is.EqualTo(1));
            Assert.That(fixture.Obstacles.Front.CurrentHealth,
                Is.EqualTo(Fixture.ObstacleHealth - Fixture.Damage));
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(fixture.Enemies.FindEnemy("right-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth));
            }
        }

        [Test]
        public void RightVolley_WithOnePenetration_HitsFirstTwoEnemiesPerSlotAndNoThirdTarget()
        {
            var fixture = new Fixture(penetration: 1);
            fixture.SpawnRow("front", 0.60d);
            fixture.SpawnRow("second", 0.75d);
            fixture.SpawnRow("third", 0.90d);

            var result = fixture.System.Resolve(fixture.Emit(CombatBranch.Right));

            Assert.That(result.DamagedTargetCount, Is.EqualTo(16));
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(fixture.Enemies.FindEnemy("front-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth - Fixture.Damage));
                Assert.That(fixture.Enemies.FindEnemy("second-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth - Fixture.Damage));
                Assert.That(fixture.Enemies.FindEnemy("third-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth));
            }
        }

        [Test]
        public void ChargingRightBuffGate_AbsorbsVolleyOnce_AddsOne_AndProtectsEnemies()
        {
            var fixture = new Fixture();
            fixture.SpawnRow("enemy", 0.60d);
            fixture.Gate.RequestGateEvent(0);
            fixture.Gate.BeginCharging();
            var intent = fixture.Emit(CombatBranch.Right);

            var result = fixture.System.Resolve(intent);
            fixture.System.Resolve(intent);

            Assert.That(result.AbsorbedByBuffGate, Is.True);
            Assert.That(result.DamagedTargetCount, Is.EqualTo(0));
            Assert.That(fixture.Gate.CurrentValue, Is.EqualTo(2));
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(fixture.Enemies.FindEnemy("enemy-" + slot).CurrentHealth,
                    Is.EqualTo(Fixture.EnemyHealth));
            }
        }

        [Test]
        public void InvalidIdsDamagePenetrationSlotCountAndBranch_AreRejectedDeterministically()
        {
            var slots = BranchSlotLayout.CreateEightSlots();
            var fixture = new Fixture();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new VolleyIntent(0, 0d, CombatBranch.Left, 1, 18, 0, -0.46d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new VolleyIntent(1, 0d, CombatBranch.Left, 0, 18, 0, -0.46d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new VolleyIntent(1, 0d, CombatBranch.Left, 1, 0, 0, -0.46d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new VolleyIntent(1, 0d, CombatBranch.Left, 1, 18, -1, -0.46d));
            Assert.Throws<ArgumentException>(() =>
                new VolleyIntent(1, 0d, (CombatBranch)99, 1, 18, 0, -0.46d));
            Assert.Throws<ArgumentException>(() =>
                new BranchSlotLayout(new double[BranchSlotLayout.RequiredSlotCount - 1]));
            Assert.Throws<ArgumentException>(() =>
                new BranchSlotLayout(new double[BranchSlotLayout.RequiredSlotCount + 1]));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new LaneAttackSystem(slots, fixture.Obstacles, fixture.Enemies, fixture.Gate, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new LaneAttackSystem(slots, fixture.Obstacles, fixture.Enemies, fixture.Gate, 18, -1));
            Assert.Throws<ArgumentException>(() =>
                fixture.System.Emit(0d, (CombatBranch)99, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                fixture.System.Resolve(default(VolleyIntent)));
        }

        private sealed class Fixture
        {
            public const int Damage = 18;
            public const int EnemyHealth = 60;
            public const int ObstacleHealth = 100;
            private double _firedAt;

            public Fixture(int penetration = 0)
            {
                Layout = BranchSlotLayout.CreateEightSlots();
                Obstacles = new ObstacleQueueController(
                    new[]
                    {
                        new ObstacleDefinition("rock-1", ObstacleHealth, "reward-1"),
                        new ObstacleDefinition("rock-2", ObstacleHealth, "reward-2"),
                        new ObstacleDefinition("rock-3", ObstacleHealth, "reward-3")
                    },
                    1d);
                Enemies = new EnemyFormationController(0.55d, BranchSlotLayout.RequiredSlotCount);
                Gate = new BuffGateController(new BuffGateConfig(1, 10));
                System = new LaneAttackSystem(
                    Layout,
                    Obstacles,
                    Enemies,
                    Gate,
                    Damage,
                    penetration);
            }

            public BranchSlotLayout Layout { get; }
            public ObstacleQueueController Obstacles { get; }
            public EnemyFormationController Enemies { get; }
            public BuffGateController Gate { get; }
            public LaneAttackSystem System { get; }

            public VolleyIntent Emit(CombatBranch branch)
            {
                _firedAt += 0.1d;
                return System.Emit(_firedAt, branch, 7);
            }

            public void SpawnRow(string idPrefix, double progress)
            {
                var row = new List<EnemySpawnSpec>(BranchSlotLayout.RequiredSlotCount);
                for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
                {
                    row.Add(new EnemySpawnSpec(
                        idPrefix + "-" + slot,
                        Layout.Coordinates[slot],
                        progress,
                        0.1d,
                        0.1d,
                        EnemyHealth));
                }

                Enemies.SpawnNormalRow(row);
            }
        }
    }
}
