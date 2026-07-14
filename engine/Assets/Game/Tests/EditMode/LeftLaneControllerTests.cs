using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Pathing;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class LeftLaneControllerTests
    {
        [Test]
        public void RecipeObstacle_ActivatesOnRequestAndAppliesItsOwnTypedEffect()
        {
            var context = RunContext.CreateDefault();
            var queue = new ObstacleQueueController(
                new[]
                {
                    new ObstacleDefinition(
                        "scheduled-rock", 20, "display", "penetration_plus", 3, true)
                },
                0.1d);
            var controller = new LeftLaneController(
                queue,
                BuffEffectPipeline.CreateDefault(context),
                0.1d,
                "gate_attack",
                99);

            Assert.That(controller.ApplyVolleyDamage(20),
                Is.EqualTo(ObstacleHitResult.Ignored));
            Assert.That(controller.ActivateObstacle("scheduled-rock"), Is.True);
            Assert.That(controller.ApplyVolleyDamage(20),
                Is.EqualTo(ObstacleHitResult.Destroyed));
            controller.Step(0.1d, 0d);

            Assert.That(context.Penetration, Is.EqualTo(3));
            Assert.That(context.Attack, Is.EqualTo(18));
        }

        [Test]
        public void SnapshotCollections_AreReadOnlyCopiesThatCannotBeRecastAndMutated()
        {
            var fixture = LeftLaneFixture.Create(18, 0.5d, 0.5d);
            var snapshot = fixture.Controller.Snapshot;

            Assert.That(snapshot.Obstacles, Is.Not.InstanceOf<System.Collections.Generic.List<LeftLaneObstacleSnapshot>>());
            Assert.That(snapshot.Rewards, Is.Not.InstanceOf<System.Collections.Generic.List<LeftLaneRewardEvent>>());
            Assert.Throws<System.NotSupportedException>(() =>
                ((System.Collections.Generic.IList<LeftLaneObstacleSnapshot>)snapshot.Obstacles)
                    .Add(default));
            Assert.That(fixture.Controller.Snapshot.Obstacles.Count, Is.EqualTo(2));
        }

        [Test]
        public void DestroyedFront_SpawnsReward_AppliesOnlyAfterArrival_ThenUnlocksNext()
        {
            var fixture = LeftLaneFixture.Create(
                frontHp: 18,
                travelSeconds: 0.5d,
                repositionSeconds: 0.5d);
            LeftLaneRewardEvent spawned = default;
            LeftLaneRewardEvent arrived = default;
            fixture.Controller.RewardSpawned += value => spawned = value;
            fixture.Controller.RewardArrived += value => arrived = value;

            var result = fixture.Controller.ApplyVolleyDamage(18);

            Assert.That(result, Is.EqualTo(ObstacleHitResult.Destroyed));
            Assert.That(fixture.Context.Attack, Is.EqualTo(18));
            Assert.That(fixture.Queue.Front.Status,
                Is.EqualTo(ObstacleStatus.Repositioning));
            Assert.That(spawned.RewardId, Is.EqualTo("display-reward"));
            Assert.That(spawned.SourceObstacleId, Is.EqualTo("rock-1"));
            Assert.That(spawned.SourcePosition, Is.EqualTo(0d));

            fixture.Controller.Step(0.49d, playerX: -0.46d);

            Assert.That(fixture.Context.Attack, Is.EqualTo(18));
            Assert.That(fixture.Controller.Snapshot.Rewards[0].Progress,
                Is.EqualTo(0.98d).Within(0.000001d));
            Assert.That(fixture.Controller.Snapshot.Rewards[0].DestinationX,
                Is.EqualTo(-0.46d));
            Assert.That(fixture.Controller.ApplyVolleyDamage(999),
                Is.EqualTo(ObstacleHitResult.Ignored));
            Assert.That(fixture.Queue.Front.CurrentHealth, Is.EqualTo(36));

            fixture.Controller.Step(0.01d, playerX: 0.46d);

            Assert.That(fixture.Context.Attack, Is.EqualTo(21));
            Assert.That(fixture.Queue.Front.Status,
                Is.EqualTo(ObstacleStatus.Attackable));
            Assert.That(fixture.Controller.Snapshot.Rewards.Count, Is.EqualTo(1));
            Assert.That(fixture.Controller.Snapshot.Rewards[0].Progress,
                Is.EqualTo(1d));
            Assert.That(fixture.Controller.Snapshot.Rewards[0].DestinationX,
                Is.EqualTo(0.46d));
            Assert.That(arrived.RewardId, Is.EqualTo("display-reward"));
            Assert.That(arrived.DestinationX, Is.EqualTo(0.46d));

            fixture.Controller.Step(0.01d, playerX: 0.46d);

            Assert.That(fixture.Controller.Snapshot.Rewards, Is.Empty);
        }

        [Test]
        public void Repositioning_UsesIndependentTimer_WhileRewardKeepsFlying()
        {
            var fixture = LeftLaneFixture.Create(
                frontHp: 18,
                travelSeconds: 1d,
                repositionSeconds: 0.25d);
            var repositionStarted = 0;
            var repositionCompleted = 0;
            fixture.Controller.ObstacleRepositionStarted += _ => repositionStarted++;
            fixture.Controller.ObstacleRepositionCompleted += _ => repositionCompleted++;

            fixture.Controller.ApplyVolleyDamage(18);
            fixture.Controller.Step(0.25d, playerX: 0.46d);

            Assert.That(repositionStarted, Is.EqualTo(1));
            Assert.That(repositionCompleted, Is.EqualTo(1));
            Assert.That(fixture.Queue.Front.Status,
                Is.EqualTo(ObstacleStatus.Attackable));
            Assert.That(fixture.Context.Attack, Is.EqualTo(18));
            Assert.That(fixture.Controller.Snapshot.Rewards[0].Progress,
                Is.EqualTo(0.25d).Within(0.000001d));

            Assert.That(fixture.Controller.ApplyVolleyDamage(1),
                Is.EqualTo(ObstacleHitResult.Damaged));
        }

        [Test]
        public void ProductionResolverReward_SpawnEventUsesPlayerXAtDetection()
        {
            var fixture = LeftLaneFixture.Create(
                frontHp: 18,
                travelSeconds: 0.5d,
                repositionSeconds: 0.5d);
            fixture.Controller.Step(0d, playerX: -0.46d);
            LeftLaneRewardEvent spawned = default;
            fixture.Controller.RewardSpawned += value => spawned = value;
            var pool = new ProjectilePool(4);
            var resolver = new CombatHitResolver(
                pool,
                new BridgePath(0.55d, -0.46d, 0.46d),
                fixture.Queue,
                new EnemyFormationController(0.55d),
                new BuffGateController(new BuffGateConfig(0, 10)),
                0.05d);
            var projectile = pool.Spawn(-0.46d, 0.75d, 1d, 18);

            var impact = resolver.Resolve(
                projectile,
                obstacleProgress: 0.72d,
                gateProgress: 1d);
            fixture.Controller.Step(0d, playerX: 0.46d);

            Assert.That(impact.Kind, Is.EqualTo(ProjectileImpactKind.Obstacle));
            Assert.That(impact.TargetDestroyed, Is.True);
            Assert.That(spawned.SourceObstacleId, Is.EqualTo("rock-1"));
            Assert.That(spawned.DestinationX, Is.EqualTo(0.46d));
            Assert.That(fixture.Controller.Snapshot.Rewards[0].DestinationX,
                Is.EqualTo(0.46d));
        }

        private sealed class LeftLaneFixture
        {
            private LeftLaneFixture(
                RunContext context,
                ObstacleQueueController queue,
                LeftLaneController controller)
            {
                Context = context;
                Queue = queue;
                Controller = controller;
            }

            public RunContext Context { get; }

            public ObstacleQueueController Queue { get; }

            public LeftLaneController Controller { get; }

            public static LeftLaneFixture Create(
                int frontHp,
                double travelSeconds,
                double repositionSeconds)
            {
                var context = RunContext.CreateDefault();
                var queue = new ObstacleQueueController(
                    new[]
                    {
                        new ObstacleDefinition(
                            "rock-1",
                            frontHp,
                            "display-reward"),
                        new ObstacleDefinition(
                            "rock-2",
                            frontHp * 2,
                            "display-reward-2")
                    },
                    travelSeconds);
                var controller = new LeftLaneController(
                    queue,
                    BuffEffectPipeline.CreateDefault(context),
                    repositionSeconds,
                    "gate_attack",
                    3);
                return new LeftLaneFixture(context, queue, controller);
            }
        }
    }
}
