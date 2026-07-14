using System.Collections.Generic;
using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class ProjectileSimulationSystemTests
    {
        [Test]
        public void SpawnVolley_CreatesEightIndependentSlotProjectilesWithCapturedMetadata()
        {
            var fixture = new Fixture();

            var spawned = fixture.Simulation.SpawnVolley(
                101L,
                2,
                CombatBranch.Right,
                1.6d,
                18,
                1);

            Assert.That(spawned.Count, Is.EqualTo(8));
            var ids = new HashSet<long>();
            for (var slot = 0; slot < spawned.Count; slot++)
            {
                var projectile = spawned[slot];
                Assert.That(ids.Add(projectile.Id), Is.True);
                Assert.That(projectile.VolleyId, Is.EqualTo(101L));
                Assert.That(projectile.EmitterId, Is.EqualTo(2));
                Assert.That(projectile.Branch, Is.EqualTo(CombatBranch.Right));
                Assert.That(projectile.SlotIndex, Is.EqualTo(slot));
                Assert.That(projectile.PreviousProgress, Is.EqualTo(0.10d));
                Assert.That(projectile.Progress, Is.EqualTo(0.10d));
                Assert.That(projectile.RemainingPenetration, Is.EqualTo(1));
            }
        }

        [Test]
        public void RightVolley_DoesNotDamageBeforeCrossing_ThenDamagesFourByEightActiveBatchAtomically()
        {
            var fixture = new Fixture();
            var activeBatch = fixture.SpawnBatch("active", 0.50d, 40);
            var nextBatch = fixture.SpawnBatch("next", 0.90d, 40);
            fixture.Simulation.SetActiveEnemyBatch(GetIds(activeBatch));
            fixture.Simulation.SpawnVolley(
                102L,
                1,
                CombatBranch.Right,
                0.40d,
                10,
                0);

            var before = fixture.Simulation.Step(0.90d);

            Assert.That(before.Impacts, Is.Empty);
            Assert.That(activeBatch,
                Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 40));
            Assert.That(nextBatch,
                Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 40));
            var collision = fixture.Simulation.Step(0.10d);
            Assert.That(collision.Impacts.Count, Is.EqualTo(32));
            Assert.That(activeBatch,
                Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 30));
            Assert.That(nextBatch,
                Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 40));
            Assert.That(fixture.Pool.ActiveCount, Is.Zero);
        }

        [Test]
        public void GrowingActiveBatch_InFlightVolleyIncludesRowsAddedBeforeImpactWithoutChangingVersion()
        {
            var fixture = new Fixture();
            var first = fixture.SpawnRow("growing-r0", 0.50d, 40);
            fixture.Simulation.BeginActiveEnemyBatch();
            fixture.Simulation.AddActiveEnemyRow(GetIds(first));
            var batchVersion = fixture.Simulation.ActiveEnemyBatchVersion;
            fixture.Simulation.SpawnVolley(
                110L,
                1,
                CombatBranch.Right,
                0.40d,
                10,
                0);

            var beforeRowsArrive = fixture.Simulation.Step(0.50d);
            var second = fixture.SpawnRow("growing-r1", 0.60d, 40);
            var third = fixture.SpawnRow("growing-r2", 0.70d, 40);
            var fourth = fixture.SpawnRow("growing-r3", 0.80d, 40);
            fixture.Simulation.AddActiveEnemyRow(GetIds(second));
            fixture.Simulation.AddActiveEnemyRow(GetIds(third));
            fixture.Simulation.AddActiveEnemyRow(GetIds(fourth));

            Assert.That(beforeRowsArrive.Impacts, Is.Empty);
            Assert.That(fixture.Simulation.ActiveEnemyBatchVersion,
                Is.EqualTo(batchVersion));
            var collision = fixture.Simulation.Step(0.50d);
            Assert.That(collision.Impacts.Count, Is.EqualTo(32));
            AssertRowHealth(first, 30);
            AssertRowHealth(second, 30);
            AssertRowHealth(third, 30);
            AssertRowHealth(fourth, 30);
        }

        [Test]
        public void BeginNextBatch_InvalidatesOldInFlightVolleyForNewBatch()
        {
            var fixture = new Fixture();
            var oldRow = fixture.SpawnRow("old-r0", 0.90d, 40);
            fixture.Simulation.BeginActiveEnemyBatch();
            fixture.Simulation.AddActiveEnemyRow(GetIds(oldRow));
            fixture.Simulation.SpawnVolley(
                111L,
                1,
                CombatBranch.Right,
                0.20d,
                10,
                0);
            fixture.Simulation.Step(0.50d);

            var nextBatch = fixture.SpawnBatch("new", 0.40d, 40);
            fixture.Simulation.BeginActiveEnemyBatch();
            for (var row = 0; row < 4; row++)
            {
                var ids = new List<string>(8);
                for (var slot = 0; slot < 8; slot++)
                {
                    ids.Add(nextBatch[(row * 8) + slot].Id);
                }

                fixture.Simulation.AddActiveEnemyRow(ids);
            }

            var result = fixture.Simulation.Step(5d);

            Assert.That(result.Impacts, Is.Empty);
            AssertRowHealth(nextBatch, 40);
            AssertRowHealth(oldRow, 40);
        }

        [Test]
        public void LeftVolley_HitsOnlyFrontObstacleAndNeverRightEnemies()
        {
            var fixture = new Fixture(obstacleHealth: 200);
            var row = fixture.SpawnRow("right", 0.50d, 50);
            fixture.Simulation.SpawnVolley(
                103L,
                1,
                CombatBranch.Left,
                1d,
                10,
                0);

            var result = fixture.Simulation.Step(0.50d);

            Assert.That(result.Impacts.Count, Is.EqualTo(8));
            Assert.That(result.Impacts,
                Has.All.Matches<ProjectileImpact>(impact =>
                    impact.Kind == ProjectileImpactKind.Obstacle));
            Assert.That(fixture.Obstacles.Front.CurrentHealth, Is.EqualTo(120));
            Assert.That(row, Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 50));
        }

        [Test]
        public void LeftVolley_DestroyedObstacleSpawnsExactlyOneReward()
        {
            var fixture = new Fixture(obstacleHealth: 50);
            fixture.Simulation.SpawnVolley(
                108L,
                1,
                CombatBranch.Left,
                1d,
                10,
                0);

            var destroyed = fixture.Simulation.Step(0.50d);
            var repeated = fixture.Simulation.Step(0.10d);

            Assert.That(destroyed.Impacts.Count, Is.EqualTo(8));
            Assert.That(destroyed.Impacts,
                Has.All.Matches<ProjectileImpact>(impact => impact.TargetDestroyed));
            Assert.That(fixture.Obstacles.Front, Is.Null);
            Assert.That(fixture.Obstacles.ActiveRewards.Count, Is.EqualTo(1));
            Assert.That(repeated.Impacts, Is.Empty);
            Assert.That(fixture.Obstacles.ActiveRewards.Count, Is.EqualTo(1));
        }

        [Test]
        public void ChargingGate_HasPriorityAndAbsorbsEveryProjectileIndependently()
        {
            var fixture = new Fixture(gateInitialValue: 1, gateMaximumValue: 20);
            var row = fixture.SpawnRow("behind-gate", 0.70d, 50);
            fixture.Gate.RequestGateEvent(0);
            fixture.Gate.BeginCharging();
            fixture.Simulation.SpawnVolley(
                104L,
                1,
                CombatBranch.Right,
                1d,
                99,
                2);

            var result = fixture.Simulation.Step(0.60d);

            Assert.That(result.Impacts.Count, Is.EqualTo(8));
            Assert.That(result.Impacts,
                Has.All.Matches<ProjectileImpact>(impact =>
                    impact.Kind == ProjectileImpactKind.BuffGate));
            Assert.That(fixture.Gate.CurrentValue, Is.EqualTo(9));
            Assert.That(row, Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 50));
            Assert.That(fixture.Pool.ActiveCount, Is.Zero);
        }

        [Test]
        public void BossVolley_EachIndependentProjectileAppliesItsOwnDamage()
        {
            var fixture = new Fixture();
            var boss = fixture.SpawnBoss("boss", 0.50d, 144);
            fixture.Simulation.SetActiveBoss(boss.Id);
            fixture.Simulation.SpawnVolley(
                112L,
                1,
                CombatBranch.Right,
                0.40d,
                18,
                0);

            var before = fixture.Simulation.Step(0.90d);

            Assert.That(before.Impacts, Is.Empty);
            Assert.That(boss.CurrentHealth, Is.EqualTo(144));
            var firstCollision = fixture.Simulation.Step(0.10d);
            Assert.That(firstCollision.Impacts.Count, Is.EqualTo(8));
            Assert.That(boss.CurrentHealth, Is.Zero);
            Assert.That(boss.IsAlive, Is.False);
            Assert.That(firstCollision.Impacts,
                Has.All.Matches<ProjectileImpact>(impact =>
                    impact.Damage == 18 &&
                    impact.TargetX == boss.X &&
                    impact.TargetProgress == boss.Progress));
        }

        [Test]
        public void FourRowBatch_ReportsEveryTargetsOwnImpactCoordinates()
        {
            var fixture = new Fixture();
            var batch = fixture.SpawnBatch("coordinates", 0.40d, 100);
            fixture.Simulation.SetActiveEnemyBatch(GetIds(batch));
            fixture.Simulation.SpawnVolley(
                114L,
                1,
                CombatBranch.Right,
                1d,
                10,
                0);

            var collision = fixture.Simulation.Step(0.40d);

            Assert.That(collision.Impacts.Count, Is.EqualTo(batch.Count));
            for (var index = 0; index < batch.Count; index++)
            {
                var enemy = batch[index];
                Assert.That(collision.Impacts,
                    Has.Some.Matches<ProjectileImpact>(impact =>
                        impact.TargetId == enemy.Id &&
                        impact.TargetX == enemy.X &&
                        impact.TargetProgress == enemy.Progress));
            }
        }

        [Test]
        public void Penetration_AllowsProjectilesToContinueAfterOneActiveBatchImpactWithoutRepeatingIt()
        {
            var fixture = new Fixture();
            var activeBatch = fixture.SpawnBatch("active", 0.40d, 30);
            fixture.Simulation.SetActiveEnemyBatch(GetIds(activeBatch));
            fixture.Simulation.SpawnVolley(
                105L,
                1,
                CombatBranch.Right,
                1d,
                10,
                1);

            var firstImpact = fixture.Simulation.Step(0.35d);

            Assert.That(firstImpact.Impacts.Count, Is.EqualTo(32));
            Assert.That(activeBatch,
                Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 20));
            Assert.That(fixture.Pool.ActiveCount, Is.EqualTo(8));
            Assert.That(fixture.Pool.Items,
                Has.All.Matches<ProjectileState>(projectile =>
                    !projectile.IsActive || projectile.RemainingPenetration == 0));

            var noRepeat = fixture.Simulation.Step(0.10d);
            Assert.That(noRepeat.Impacts, Is.Empty);
            Assert.That(activeBatch,
                Has.All.Matches<EnemyState>(enemy => enemy.CurrentHealth == 20));

            fixture.Simulation.Step(1d);
            Assert.That(fixture.Pool.ActiveCount, Is.Zero);
        }

        [Test]
        public void ActiveBatch_KeepsIndependentHealthAndDeathPerMonster()
        {
            var fixture = new Fixture();
            var batch = fixture.SpawnBatch("mixed-health", 0.40d, 40);
            fixture.Enemies.ApplyDamage(batch[0].Id, 35);
            fixture.Simulation.SetActiveEnemyBatch(GetIds(batch));
            fixture.Simulation.SpawnVolley(
                109L,
                1,
                CombatBranch.Right,
                1d,
                10,
                0);

            var result = fixture.Simulation.Step(0.35d);

            Assert.That(batch[0].IsAlive, Is.False);
            Assert.That(batch[0].CurrentHealth, Is.Zero);
            for (var index = 1; index < batch.Count; index++)
            {
                Assert.That(batch[index].CurrentHealth, Is.EqualTo(30));
            }

            Assert.That(result.Impacts,
                Has.Exactly(1).Matches<ProjectileImpact>(impact =>
                    impact.TargetDestroyed));
        }

        [Test]
        public void ReleasedVolley_ReusesPoolObjectsWithNewProjectileIds()
        {
            var fixture = new Fixture(maximumProgress: 0.30d);
            var first = fixture.Simulation.SpawnVolley(
                106L,
                1,
                CombatBranch.Right,
                1d,
                10,
                0);
            var firstReferences = new List<ProjectileState>(first);
            var firstIds = new List<long>();
            for (var index = 0; index < first.Count; index++)
            {
                firstIds.Add(first[index].Id);
            }

            fixture.Simulation.Step(0.30d);
            var second = fixture.Simulation.SpawnVolley(
                107L,
                1,
                CombatBranch.Left,
                1d,
                10,
                0);

            Assert.That(second.Count, Is.EqualTo(8));
            for (var index = 0; index < second.Count; index++)
            {
                Assert.That(second[index], Is.SameAs(firstReferences[index]));
                Assert.That(second[index].Id, Is.Not.EqualTo(firstIds[index]));
                Assert.That(second[index].VolleyId, Is.EqualTo(107L));
                Assert.That(second[index].Branch, Is.EqualTo(CombatBranch.Left));
            }
        }

        [Test]
        public void SpawnVolley_RejectsInvalidMetadataAndInsufficientPoolAtomically()
        {
            var fixture = new Fixture(poolCapacity: 7);

            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                fixture.Simulation.SpawnVolley(0L, 1, CombatBranch.Left, 1d, 10, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                fixture.Simulation.SpawnVolley(1L, 0, CombatBranch.Left, 1d, 10, 0));
            Assert.Throws<System.InvalidOperationException>(() =>
                fixture.Simulation.SpawnVolley(1L, 1, CombatBranch.Left, 1d, 10, 0));
            Assert.That(fixture.Pool.ActiveCount, Is.Zero);
        }

        private sealed class Fixture
        {
            public Fixture(
                int obstacleHealth = 1000,
                int gateInitialValue = 0,
                int gateMaximumValue = 120,
                int poolCapacity = 32,
                double maximumProgress = 1.25d)
            {
                Pool = new ProjectilePool(poolCapacity);
                Layout = BranchSlotLayout.CreateEightSlots();
                Obstacles = new ObstacleQueueController(
                    new[]
                    {
                        new ObstacleDefinition("crate", obstacleHealth, "reward")
                    },
                    1d);
                Enemies = new EnemyFormationController(0.55d, 8);
                Gate = new BuffGateController(
                    new BuffGateConfig(gateInitialValue, gateMaximumValue));
                Simulation = new ProjectileSimulationSystem(
                    Pool,
                    Layout,
                    Obstacles,
                    Enemies,
                    Gate,
                    0.10d,
                    0.50d,
                    0.55d,
                    maximumProgress);
            }

            public ProjectilePool Pool { get; }

            public BranchSlotLayout Layout { get; }

            public ObstacleQueueController Obstacles { get; }

            public EnemyFormationController Enemies { get; }

            public BuffGateController Gate { get; }

            public ProjectileSimulationSystem Simulation { get; }

            public IReadOnlyList<EnemyState> SpawnRow(
                string prefix,
                double progress,
                int health)
            {
                var specs = new List<EnemySpawnSpec>(8);
                for (var slot = 0; slot < 8; slot++)
                {
                    specs.Add(new EnemySpawnSpec(
                        prefix + "-" + slot,
                        Layout.Coordinates[slot],
                        progress,
                        0.1d,
                        0.1d,
                        health));
                }

                var firstIndex = Enemies.Enemies.Count;
                Enemies.SpawnNormalRow(specs);
                var row = new List<EnemyState>(8);
                for (var index = firstIndex; index < Enemies.Enemies.Count; index++)
                {
                    row.Add(Enemies.Enemies[index]);
                }

                return row.AsReadOnly();
            }

            public IReadOnlyList<EnemyState> SpawnBatch(
                string prefix,
                double frontProgress,
                int health)
            {
                var batch = new List<EnemyState>(32);
                for (var row = 0; row < 4; row++)
                {
                    var spawned = SpawnRow(
                        prefix + "-r" + row,
                        frontProgress + (row * 0.10d),
                        health);
                    for (var index = 0; index < spawned.Count; index++)
                    {
                        batch.Add(spawned[index]);
                    }
                }

                return batch.AsReadOnly();
            }

            public EnemyState SpawnBoss(
                string id,
                double progress,
                int health)
            {
                Enemies.SpawnBoss(new EnemySpawnSpec(
                    id,
                    0d,
                    progress,
                    0.1d,
                    0.1d,
                    health));
                return Enemies.Enemies[Enemies.Enemies.Count - 1];
            }
        }

        private static IReadOnlyList<string> GetIds(
            IReadOnlyList<EnemyState> enemies)
        {
            var ids = new List<string>(enemies.Count);
            for (var index = 0; index < enemies.Count; index++)
            {
                ids.Add(enemies[index].Id);
            }

            return ids.AsReadOnly();
        }

        private static void AssertRowHealth(
            IReadOnlyList<EnemyState> enemies,
            int expectedHealth)
        {
            Assert.That(enemies,
                Has.All.Matches<EnemyState>(enemy =>
                    enemy.CurrentHealth == expectedHealth));
        }
    }
}
