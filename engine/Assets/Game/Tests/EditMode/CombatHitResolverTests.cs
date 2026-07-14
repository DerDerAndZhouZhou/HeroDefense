using GuardBridge.Core.Combat;
using GuardBridge.Core.Pathing;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class CombatHitResolverTests
    {
        [Test]
        public void LeftProjectileHitsOnlyAttackableFrontObstacleAfterSplit()
        {
            var fixture = CreateFixture();
            var shared = fixture.Pool.Spawn(-0.5d, 0.50d, 1d, 10);
            var left = fixture.Pool.Spawn(-0.5d, 0.70d, 1d, 10);

            Assert.That(fixture.Resolver.Resolve(shared, 0.65d, 0.75d).Kind,
                Is.EqualTo(ProjectileImpactKind.None));
            var impact = fixture.Resolver.Resolve(left, 0.65d, 0.75d);

            Assert.That(impact.Kind, Is.EqualTo(ProjectileImpactKind.Obstacle));
            Assert.That(impact.TargetId, Is.EqualTo("crate"));
            Assert.That(impact.TargetDestroyed, Is.True);
            Assert.That(left.IsActive, Is.False);
        }

        [Test]
        public void RightProjectileHitsNearestAlignedLivingEnemyOnly()
        {
            var fixture = CreateFixture();
            fixture.Enemies.SpawnNormalRow(new[]
            {
                Enemy("near", 0.50d, 0.60d), Enemy("far", 0.50d, 0.80d),
                Enemy("side-a", 0.20d, 0.60d), Enemy("side-b", 0.80d, 0.60d)
            });
            var projectile = fixture.Pool.Spawn(0.50d, 0.65d, 1d, 10);

            var impact = fixture.Resolver.Resolve(projectile, 0.65d, 0.75d);

            Assert.That(impact.Kind, Is.EqualTo(ProjectileImpactKind.Enemy));
            Assert.That(impact.TargetId, Is.EqualTo("near"));
            Assert.That(impact.TargetDestroyed, Is.True);
            Assert.That(fixture.Enemies.FindEnemy("far").IsAlive, Is.True);
        }

        [Test]
        public void ChargingGateAbsorbsRightProjectileAndAddsExactlyOne()
        {
            var fixture = CreateFixture();
            fixture.Gate.RequestGateEvent(0);
            fixture.Gate.BeginCharging();
            var projectile = fixture.Pool.Spawn(0.50d, 0.80d, 1d, 99);

            var impact = fixture.Resolver.Resolve(projectile, 0.65d, 0.75d);

            Assert.That(impact.Kind, Is.EqualTo(ProjectileImpactKind.BuffGate));
            Assert.That(fixture.Gate.CurrentValue, Is.EqualTo(2));
            Assert.That(projectile.IsActive, Is.False);
        }

        private static Fixture CreateFixture()
        {
            var pool = new ProjectilePool(8);
            var obstacles = new ObstacleQueueController(
                new[] { new ObstacleDefinition("crate", 10, "reward") }, 1d);
            var enemies = new EnemyFormationController(0.55d);
            var gate = new BuffGateController(new BuffGateConfig(1, 5));
            var resolver = new CombatHitResolver(
                pool,
                new BridgePath(0.55d, -0.5d, 0.5d),
                obstacles,
                enemies,
                gate,
                0.05d);
            return new Fixture(pool, enemies, gate, resolver);
        }

        private static EnemySpawnSpec Enemy(string id, double x, double progress)
        {
            return new EnemySpawnSpec(id, x, progress, 0.1d, 0.1d, 10);
        }

        private sealed class Fixture
        {
            public Fixture(
                ProjectilePool pool,
                EnemyFormationController enemies,
                BuffGateController gate,
                CombatHitResolver resolver)
            {
                Pool = pool;
                Enemies = enemies;
                Gate = gate;
                Resolver = resolver;
            }

            public ProjectilePool Pool { get; }
            public EnemyFormationController Enemies { get; }
            public BuffGateController Gate { get; }
            public CombatHitResolver Resolver { get; }
        }
    }
}
