using System;
using System.Collections.Generic;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;
using GuardBridge.Core.Session;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class RunSessionTests
    {
        [Test]
        public void EndToEnd_BeginsCollectsOpeningBuffsRunsRecipeAndWinsOnce()
        {
            var fixture = CreateFixture("end-to-end");
            var session = fixture.Session;

            session.Begin();
            AdvanceFully(session, 2.5d);
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 2.5d);
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 5.7d);

            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.Combat));
            Assert.That(session.Snapshot.Attack, Is.EqualTo(36));
            Assert.That(session.Snapshot.PeopleCount, Is.EqualTo(2));
            Assert.That(session.Snapshot.FireRate, Is.EqualTo(9.6d).Within(0.000001d));

            ClearCurrentNormalContent(session);
            Assert.That(session.Snapshot.GateActive, Is.True);
            AdvanceFully(session, 7d);
            ClearCurrentNormalContent(session);
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 55d);

            Assert.That(session.Snapshot.Phase,
                Is.EqualTo(GameFlowPhase.Boss).Or.EqualTo(GameFlowPhase.ResultWin));
            if (session.Snapshot.Phase == GameFlowPhase.Boss)
            {
                Assert.That(session.Snapshot.BossActive, Is.True);
                session.SelectBranch(CombatBranch.Right);
                var bossBefore = session.Snapshot.Boss.CurrentHealth;
                session.FireVolley();
                Assert.That(session.Snapshot.Boss.CurrentHealth,
                    Is.EqualTo(bossBefore), "Firing must not deal remote instant damage.");
                var bossGuard = 0;
                while (session.Snapshot.Phase == GameFlowPhase.Boss &&
                       bossGuard++ < 600)
                {
                    AdvanceFully(session, RunSession.FixedStepSeconds);
                }

                Assert.That(bossGuard, Is.LessThan(600));
            }

            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.ResultWin));
            Assert.That(session.Snapshot.Result, Is.EqualTo(RunOutcome.Win));
            Assert.That(fixture.Repository.ResolvedSaveCount, Is.EqualTo(1));

            session.FireVolley();
            AdvanceFully(session, 10d);
            Assert.That(fixture.Repository.ResolvedSaveCount, Is.EqualTo(1));
            Assert.That(session.DrainEvents(), Has.None.Property("Kind")
                .EqualTo(RunSessionEventKind.RunFailed));
        }

        [Test]
        public void FixedStepChunking_LargeAndSmallDeltasReplayIdentically()
        {
            var large = CreateFixture("large").Session;
            var small = CreateFixture("small").Session;
            large.Begin();
            small.Begin();
            large.SelectBranch(CombatBranch.Right);
            small.SelectBranch(CombatBranch.Right);

            large.Advance(11d);
            DrainBacklog(large);
            for (var index = 0; index < 660; index++)
            {
                small.Advance(RunSession.FixedStepSeconds);
            }

            AssertSnapshotsEqual(large.Snapshot, small.Snapshot);
            Assert.That(EventSignatures(large.DrainEvents()),
                Is.EqualTo(EventSignatures(small.DrainEvents())));
        }

        [Test]
        public void FixedStep_StrictBoundaryNeverAuthorizesUnaccumulatedTime()
        {
            const double epsilon = 0.000000001d;
            var below = CreateFixture("below-step").Session;
            below.Begin();
            below.Advance(RunSession.FixedStepSeconds - epsilon);
            Assert.That(below.Snapshot.ElapsedTime, Is.Zero);
            Assert.That(below.Snapshot.PendingTime, Is.GreaterThanOrEqualTo(0d));

            var above = CreateFixture("above-step").Session;
            above.Begin();
            above.Advance(RunSession.FixedStepSeconds + epsilon);
            Assert.That(above.Snapshot.ElapsedTime,
                Is.EqualTo(RunSession.FixedStepSeconds).Within(0.0000000001d));
            Assert.That(above.Snapshot.PendingTime, Is.GreaterThanOrEqualTo(0d));
        }

        [Test]
        public void FixedStep_AwkwardFractionsMatchSingleDeltaAndAdvanceZeroDrainsBacklog()
        {
            var fractions = CreateFixture("fractions", 3).Session;
            var single = CreateFixture("single-fraction", 3).Session;
            fractions.Begin();
            single.Begin();
            for (var index = 0; index < 100; index++)
            {
                fractions.Advance(0.001d);
            }

            single.Advance(0.1d);
            DrainBacklog(fractions);
            DrainBacklog(single);

            Assert.That(fractions.Snapshot.ElapsedTime,
                Is.EqualTo(single.Snapshot.ElapsedTime).Within(0.0000000001d));
            Assert.That(fractions.Snapshot.PendingTime, Is.GreaterThanOrEqualTo(0d));
            Assert.That(single.Snapshot.PendingTime, Is.GreaterThanOrEqualTo(0d));
        }

        [Test]
        public void GeneratedRecipe_OpeningOwnsGlobalClockAndFirstCardIsDueAfterLanding()
        {
            var recipe = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault())
                .Generate("production-clock", "foundation-1", new PlayerProgress());
            var fixture = CreateFixture("production-clock", recipe);
            var session = fixture.Session;

            session.Begin();
            AdvanceFully(session, 10d);
            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.Landing));
            Assert.That(session.Snapshot.ScheduledTime,
                Is.EqualTo(10d).Within(0.000000001d));
            AdvanceFully(session, 0.7d);

            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.Combat));
            Assert.That(session.Snapshot.ScheduledTime,
                Is.EqualTo(10d).Within(0.000000001d));
            Assert.That(session.Snapshot.ActiveEvent.ContentId,
                Is.EqualTo(recipe.BridgeEvents[0].ContentId));
            Assert.That(recipe.PredictedDurationSeconds, Is.InRange(70, 90));
            Assert.That(recipe.PredictedDurationSeconds,
                Is.EqualTo(recipe.Finale.ScheduledStartSeconds +
                    recipe.Finale.DurationSeconds));
        }

        [Test]
        public void OpeningStats_DriveEmittedIntentAndActualEnemyHealth()
        {
            var fixture = CreateFixture("opening-live-stats");
            var session = fixture.Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 10.7d);
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, RunSession.FixedStepSeconds);
            var target = session.Snapshot.Enemies[0];
            var before = target.CurrentHealth;
            session.DrainEvents();

            session.FireVolley();

            var volley = FindLastVolley(session.DrainEvents());
            Assert.That(volley.Damage, Is.EqualTo(session.Snapshot.Attack));
            Assert.That(FindEnemy(session.Snapshot, target.Id).CurrentHealth,
                Is.EqualTo(before), "Target HP must not change before collision.");
            AdvanceFully(session, 0.8d);
            var after = FindEnemy(session.Snapshot, target.Id).CurrentHealth;
            Assert.That(after, Is.LessThan(before));
        }

        [Test]
        public void LeftReward_ChangesLaterIntentAndActualObstacleHealth()
        {
            var fixture = CreateFixture("left-reward-live-stats");
            var session = fixture.Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 10.7d);
            session.DrainEvents();

            var firstBefore = session.Snapshot.LeftLane.Obstacles[0].CurrentHealth;
            session.FireVolley();
            var beforeIntent = FindLastVolley(session.DrainEvents());
            Assert.That(session.Snapshot.LeftLane.Obstacles[0].CurrentHealth,
                Is.EqualTo(firstBefore), "Obstacle HP must not change before collision.");
            AdvanceFully(session, 0.5d);
            Assert.That(session.Snapshot.LeftLane.Obstacles[0].CurrentHealth,
                Is.LessThan(firstBefore));
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 0.65d);
            Assert.That(session.Snapshot.Attack,
                Is.EqualTo(beforeIntent.Damage + 3));
            AdvanceFully(session, 0.45d);

            session.SelectBranch(CombatBranch.Left);
            var secondBefore = session.Snapshot.LeftLane.Obstacles[1].CurrentHealth;
            session.DrainEvents();
            session.FireVolley();
            var afterIntent = FindLastVolley(session.DrainEvents());
            Assert.That(afterIntent.Damage, Is.EqualTo(beforeIntent.Damage + 3));
            Assert.That(session.Snapshot.LeftLane.Obstacles[1].CurrentHealth,
                Is.EqualTo(secondBefore), "Second obstacle must wait for projectile contact.");
            AdvanceFully(session, 0.5d);
            Assert.That(session.Snapshot.LeftLane.Obstacles[1].CurrentHealth,
                Is.LessThan(secondBefore));
        }

        [Test]
        public void RightGate_ChangesLaterIntentAndActualEnemyHealth()
        {
            var fixture = CreateFixture("gate-live-stats");
            var session = fixture.Session;
            session.Begin();
            AdvanceFully(session, 2.5d);
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 2.5d);
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 5.7d);
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, RunSession.FixedStepSeconds);
            session.DrainEvents();

            var first = session.Snapshot.Enemies[0];
            session.FireVolley();
            var beforeIntent = FindLastVolley(session.DrainEvents());
            Assert.That(FindEnemy(session.Snapshot, first.Id).CurrentHealth,
                Is.EqualTo(first.CurrentHealth),
                "Enemy HP must not change before projectile collision.");
            AdvanceFully(session, 0.8d);
            Assert.That(FindEnemy(session.Snapshot, first.Id).CurrentHealth,
                Is.LessThan(first.CurrentHealth));
            ClearCurrentNormalContent(session);
            AdvanceFully(session, 7d);
            Assert.That(session.Snapshot.Attack, Is.GreaterThan(beforeIntent.Damage));
            session.DrainEvents();
            session.FireVolley();
            var afterIntent = FindLastVolley(session.DrainEvents());

            Assert.That(afterIntent.Damage, Is.EqualTo(session.Snapshot.Attack));
            Assert.That(afterIntent.Damage, Is.GreaterThan(beforeIntent.Damage));
        }

        [Test]
        public void BossLethalVolleyWinsBeforeContactInSameFixedStepAndPersistsOnce()
        {
            var fixture = CreateArbitrationFixture();
            var session = fixture.Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 61.7d);
            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.Boss));
            session.DrainEvents();

            session.SelectBranch(CombatBranch.Right);
            var rightVolleyQueued = false;
            for (var step = 0; step < 120 && !rightVolleyQueued; step++)
            {
                session.Advance(RunSession.FixedStepSeconds);
                var queued = session.DrainEvents();
                for (var index = 0; index < queued.Count; index++)
                {
                    if (queued[index].Kind == RunSessionEventKind.VolleyRequested &&
                        queued[index].Branch == CombatBranch.Right)
                    {
                        rightVolleyQueued = true;
                        break;
                    }
                }
            }

            Assert.That(rightVolleyQueued, Is.True);
            var bossBefore = session.Snapshot.Boss.CurrentHealth;
            Assert.That(bossBefore, Is.GreaterThan(0));
            AdvanceFully(session, 1d);

            var terminal = session.DrainEvents();
            Assert.That(session.Snapshot.Result, Is.EqualTo(RunOutcome.Win));
            Assert.That(SelectKinds(terminal,
                RunSessionEventKind.RunWon,
                RunSessionEventKind.RunFailed),
                Is.EqualTo(new[] { RunSessionEventKind.RunWon }));
            Assert.That(fixture.Repository.ResolvedSaveCount, Is.EqualTo(1));
            session.Advance(1d);
            Assert.That(fixture.Repository.ResolvedSaveCount, Is.EqualTo(1));
        }

        [Test]
        public void CombatPeoplePickup_RollsToPlayerDisappearsAndAddsSecondEmitter()
        {
            var enemyA = RunContentCatalog.CreateCard(
                RunEventKind.EnemyEncounter, "safe_enemy", 10, 0, 0, 1d);
            var pickup = RunContentCatalog.CreateCard(
                RunEventKind.CombatBuffPickup,
                "combat_people_plus_1",
                0,
                6,
                8,
                1d);
            var enemyB = RunContentCatalog.CreateCard(
                RunEventKind.EnemyEncounter, "safe_enemy", 10, 0, 12, 1d);
            var finale = RunContentCatalog.CreateCard(
                RunEventKind.FinaleBoss, "safe_boss", 20, 0, 70, 1d);
            var recipe = new RunRecipe(
                77,
                1d,
                79,
                40,
                6,
                new[]
                {
                    new RopeBuffChoice("attack_x2", "attack_plus_2"),
                    new RopeBuffChoice("attack_plus_2", "attack_x2"),
                    new RopeBuffChoice("attack_x2", "attack_plus_2")
                },
                new[] { enemyA, pickup, enemyB },
                finale,
                false);
            var session = CreateFixture("combat-pickup", recipe).Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 10.7d);
            ClearCurrentNormalContent(session);
            session.SelectBranch(CombatBranch.Right);

            var guard = 0;
            while ((session.Snapshot.ActiveEvent == null ||
                    session.Snapshot.ActiveEvent.Kind != RunEventKind.CombatBuffPickup) &&
                   guard++ < 600)
            {
                AdvanceFully(session, RunSession.FixedStepSeconds);
            }

            Assert.That(guard, Is.LessThan(600));
            Assert.That(session.Snapshot.CombatBuffPickups.Count, Is.EqualTo(1));
            var peopleBefore = session.Snapshot.PeopleCount;
            session.DrainEvents();
            AdvanceFully(session, 4.1d);

            Assert.That(session.Snapshot.CombatBuffPickups, Is.Empty);
            Assert.That(session.Snapshot.PeopleCount,
                Is.EqualTo(Math.Min(2, peopleBefore + 1)));
            var collected = session.DrainEvents();
            Assert.That(collected,
                Has.Exactly(1).Property("Kind")
                    .EqualTo(RunSessionEventKind.BuffPickupCollected));
            AdvanceFully(session, 0.25d);
            Assert.That(session.Snapshot.Projectiles,
                Has.Some.Property("EmitterId").EqualTo(2));
        }

        [Test]
        public void CatchUpCap_CarriesAllUnprocessedTimeForward()
        {
            var session = CreateFixture("backlog", 5).Session;
            session.Begin();

            session.Advance(1d);

            Assert.That(session.Snapshot.ElapsedTime,
                Is.EqualTo(5d * RunSession.FixedStepSeconds).Within(0.000000001d));
            Assert.That(session.Snapshot.PendingTime,
                Is.EqualTo(1d - (5d * RunSession.FixedStepSeconds)).Within(0.000000001d));

            DrainBacklog(session);
            Assert.That(session.Snapshot.ElapsedTime, Is.EqualTo(1d).Within(0.000000001d));
            Assert.That(session.Snapshot.PendingTime, Is.LessThan(RunSession.FixedStepSeconds));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        [TestCase(-0.01d)]
        public void Advance_RejectsInvalidPresentationDelta(double deltaTime)
        {
            var session = CreateFixture("invalid-delta").Session;
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Advance(deltaTime));
        }

        [Test]
        public void RecipeOrdering_NaturalClearThenGateThenSecondBatchThenBoss()
        {
            var session = CreateFixture("ordering").Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 10.7d);
            var ordered = new List<RunSessionEvent>();
            ordered.AddRange(session.DrainEvents());

            ClearCurrentNormalContent(session);
            ordered.AddRange(session.DrainEvents());
            AdvanceFully(session, 8d);
            ordered.AddRange(session.DrainEvents());
            AdvanceFully(session, 7d);
            ordered.AddRange(session.DrainEvents());
            ClearCurrentNormalContent(session);
            ordered.AddRange(session.DrainEvents());
            AdvanceFully(session, 55d);
            ordered.AddRange(session.DrainEvents());

            Assert.That(SelectKinds(ordered,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.GateAppeared,
                    RunSessionEventKind.BossAppeared),
                Is.EqualTo(new[]
                {
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.GateAppeared,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.NormalRowSpawnRequested,
                    RunSessionEventKind.BossAppeared
                }));
        }

        [Test]
        public void ContactFail_IsTerminalAndPersistsExactlyOnce()
        {
            var fixture = CreateFixture("contact-fail");
            var session = fixture.Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Left);
            AdvanceFully(session, 25d);

            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.ResultFail));
            Assert.That(session.Snapshot.Result, Is.EqualTo(RunOutcome.Fail));
            Assert.That(fixture.Repository.ResolvedSaveCount, Is.EqualTo(1));

            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 100d);
            Assert.That(session.Snapshot.Phase, Is.EqualTo(GameFlowPhase.ResultFail));
            Assert.That(fixture.Repository.ResolvedSaveCount, Is.EqualTo(1));
            Assert.That(session.DrainEvents(), Has.None.Property("Kind")
                .EqualTo(RunSessionEventKind.RunWon));
        }

        [Test]
        public void DrainEvents_AcknowledgesOneShotEventsWithoutSnapshotReEmission()
        {
            var session = CreateFixture("drain").Session;
            session.Begin();
            var first = session.DrainEvents();
            var snapshotSequence = session.Snapshot.SequenceId;

            Assert.That(first, Has.Some.Property("Kind")
                .EqualTo(RunSessionEventKind.PhaseChanged));
            Assert.That(session.DrainEvents(), Is.Empty);
            Assert.That(session.Snapshot.SequenceId, Is.EqualTo(snapshotSequence));
        }

        [Test]
        public void VolleyRequest_IsNotReEmittedAfterItIsDrainedAndResolved()
        {
            var session = CreateFixture("volley-one-shot").Session;
            session.Begin();
            session.SelectBranch(CombatBranch.Right);
            AdvanceFully(session, 10.7d);
            session.DrainEvents();

            Assert.That(session.FireVolley(), Is.True);
            var first = session.DrainEvents();
            Assert.That(SelectKinds(first, RunSessionEventKind.VolleyRequested),
                Has.Length.EqualTo(1));
            Assert.That(session.DrainEvents(), Is.Empty);
        }

        [Test]
        public void GameFlowController_RejectsIllegalDuplicateAndTerminalTransitions()
        {
            var flow = new GameFlowController();
            var phases = new List<GameFlowPhase>();
            flow.PhaseChanged += phases.Add;

            Assert.That(flow.TryTransition(GameFlowPhase.Opening), Is.True);
            Assert.That(flow.TryTransition(GameFlowPhase.Opening), Is.False);
            Assert.That(flow.TryTransition(GameFlowPhase.Combat), Is.False);
            Assert.That(flow.TryTransition(GameFlowPhase.Landing), Is.True);
            Assert.That(flow.TryTransition(GameFlowPhase.Combat), Is.True);
            Assert.That(flow.TryTransition(GameFlowPhase.Boss), Is.True);
            Assert.That(flow.TryTransition(GameFlowPhase.ResultWin), Is.True);
            Assert.That(flow.TryTransition(GameFlowPhase.ResultFail), Is.False);
            Assert.That(phases, Is.EqualTo(new[]
            {
                GameFlowPhase.Opening,
                GameFlowPhase.Landing,
                GameFlowPhase.Combat,
                GameFlowPhase.Boss,
                GameFlowPhase.ResultWin
            }));
        }

        [Test]
        public void SameRecipeAndInputs_ReplaySameOrderedSnapshotAndEventSequence()
        {
            var first = Replay("replay-a");
            var second = Replay("replay-b");
            Assert.That(first, Is.EqualTo(second));
        }

        private static string Replay(string sessionId)
        {
            var session = CreateFixture(sessionId).Session;
            var trace = new List<string>();
            session.Begin();
            session.SelectBranch(CombatBranch.Left);
            for (var index = 0; index < 150; index++)
            {
                session.Advance(0.02d);
                AppendTrace(trace, session);
            }

            session.SelectBranch(CombatBranch.Right);
            for (var index = 0; index < 450; index++)
            {
                session.Advance(0.02d);
                AppendTrace(trace, session);
            }

            return string.Join("|", trace);
        }

        private static void AppendTrace(ICollection<string> trace, RunSession session)
        {
            var snapshot = session.Snapshot;
            trace.Add(snapshot.SequenceId + ":" + snapshot.Phase + ":" +
                snapshot.Attack + ":" + snapshot.PeopleCount + ":" +
                snapshot.RightLane.SpawnedRowCount + ":" +
                snapshot.RightLane.AliveEnemyCount);
            var events = session.DrainEvents();
            for (var index = 0; index < events.Count; index++)
            {
                trace.Add("E:" + events[index]);
            }
        }

        private static void ClearCurrentNormalContent(RunSession session)
        {
            for (var row = 0; row < RightLaneDirector.RowsPerBatch; row++)
            {
                AdvanceFully(session, row == 0 ? 0d : 2d);
                session.FireVolley();
            }

            AdvanceFully(session, RunSession.FixedStepSeconds);
        }

        private static Fixture CreateFixture(string sessionId, int catchUpCap = 8)
        {
            var context = RunContext.CreateDefault();
            var effects = BuffEffectPipeline.CreateDefault(context);
            var formation = new EnemyFormationController(0.55d, 8);
            var gate = new BuffGateController(new BuffGateConfig(0, 120));
            var obstacles = new ObstacleQueueController(
                new[]
                {
                    new ObstacleDefinition(
                        "rock-1", 100, "reward-1", "gate_attack", 3, false),
                    new ObstacleDefinition(
                        "rock-2", 100, "reward-2", "gate_attack", 3, false)
                },
                0.65d);
            var left = new LeftLaneController(
                obstacles,
                effects,
                0.45d,
                "reward_fire_rate",
                2);
            var recipe = CreateRecipe();
            var rightEvents = new List<RunEventCard>();
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                var card = recipe.BridgeEvents[index];
                if (card.Kind == RunEventKind.EnemyEncounter ||
                    card.Kind == RunEventKind.BuffGate)
                {
                    rightEvents.Add(card);
                }
            }

            rightEvents.Add(recipe.Finale);
            var right = new RightLaneDirector(
                rightEvents,
                context,
                formation,
                gate);
            var attacks = new LaneAttackSystem(
                BranchSlotLayout.CreateEightSlots(),
                obstacles,
                formation,
                gate,
                context);
            var repository = new CountingRepository();
            var session = new RunSession(
                sessionId,
                recipe,
                context,
                effects,
                left,
                right,
                attacks,
                CreateProjectileSimulation(obstacles, formation, gate),
                new RunProgressService(repository),
                catchUpCap);
            return new Fixture(session, repository);
        }

        private static Fixture CreateFixture(string sessionId, RunRecipe recipe)
        {
            var context = RunContext.CreateDefault();
            var effects = BuffEffectPipeline.CreateDefault(context);
            var formation = new EnemyFormationController(0.55d, 8);
            var gate = new BuffGateController(new BuffGateConfig(0, 120));
            var definitions = new List<ObstacleDefinition>();
            var rightEvents = new List<RunEventCard>();
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                var card = recipe.BridgeEvents[index];
                if (card.Kind == RunEventKind.ObstacleReward)
                {
                    definitions.Add(ObstacleDefinition.FromCard(card));
                }
                else if (card.Kind == RunEventKind.EnemyEncounter ||
                         card.Kind == RunEventKind.BuffGate)
                {
                    rightEvents.Add(card);
                }
            }

            rightEvents.Add(recipe.Finale);
            var obstacles = new ObstacleQueueController(definitions, 0.65d);
            var left = new LeftLaneController(
                obstacles, effects, 0.45d, "reward_fire_rate", 0);
            var right = new RightLaneDirector(
                rightEvents, context, formation, gate);
            var repository = new CountingRepository();
            return new Fixture(
                new RunSession(
                    sessionId,
                    recipe,
                    context,
                    effects,
                    left,
                    right,
                    new LaneAttackSystem(
                        BranchSlotLayout.CreateEightSlots(),
                        obstacles,
                        formation,
                        gate,
                        context),
                    CreateProjectileSimulation(obstacles, formation, gate),
                    new RunProgressService(repository)),
                repository);
        }

        private static ArbitrationFixture CreateArbitrationFixture()
        {
            var context = RunContext.CreateDefault();
            var effects = BuffEffectPipeline.CreateDefault(context);
            var formation = new EnemyFormationController(0.55d, 8);
            var gate = new BuffGateController(new BuffGateConfig(0, 10));
            var obstacles = new ObstacleQueueController(
                new[] { new ObstacleDefinition("sink", 999999, "sink") }, 1d);
            var left = new LeftLaneController(
                obstacles, effects, 0.5d, "gate_attack", 0);
            var finale = RunContentCatalog.CreateCard(
                RunEventKind.FinaleBoss, "safe_boss", 20, 0, 61, 1d);
            var recipe = new RunRecipe(
                9, 1d, 70, 20, 0,
                new[]
                {
                    new RopeBuffChoice("attack_x2", "attack_plus_2"),
                    new RopeBuffChoice("people_plus_1", "attack_plus_2"),
                    new RopeBuffChoice("attack_plus_2", "attack_x2")
                },
                new RunEventCard[0],
                finale,
                false);
            var right = new RightLaneDirector(
                new[] { finale }, context, formation, gate);
            var repository = new CountingRepository();
            var attacks = new LaneAttackSystem(
                BranchSlotLayout.CreateEightSlots(),
                obstacles,
                formation,
                gate,
                finale.HitPoints,
                0);
            return new ArbitrationFixture(
                new RunSession(
                    "arbitration", recipe, context, effects, left, right,
                    attacks,
                    CreateProjectileSimulation(obstacles, formation, gate),
                    new RunProgressService(repository)),
                repository,
                formation);
        }

        private static RunRecipe CreateRecipe()
        {
            var choices = new[]
            {
                new RopeBuffChoice("attack_x2", "attack_plus_2"),
                new RopeBuffChoice("people_plus_1", "attack_plus_2"),
                new RopeBuffChoice("attack_x2", "people_plus_1")
            };
            var events = new[]
            {
                RunContentCatalog.CreateCard(
                    RunEventKind.EnemyEncounter, "safe_enemy", 10, 0, 0, 1d),
                RunContentCatalog.CreateCard(
                    RunEventKind.BuffGate, "safe_gate", 0, 5, 8, 1d),
                RunContentCatalog.CreateCard(
                    RunEventKind.EnemyEncounter, "safe_enemy", 10, 0, 15, 1d)
            };
            var finale = RunContentCatalog.CreateCard(
                RunEventKind.FinaleBoss, "safe_boss", 20, 0, 70, 1d);
            return new RunRecipe(
                42,
                1d,
                79,
                40,
                5,
                choices,
                events,
                finale,
                false);
        }

        private static ProjectileSimulationSystem CreateProjectileSimulation(
            ObstacleQueueController obstacles,
            EnemyFormationController formation,
            BuffGateController gate)
        {
            return new ProjectileSimulationSystem(
                new ProjectilePool(512),
                BranchSlotLayout.CreateEightSlots(),
                obstacles,
                formation,
                gate,
                0.08d,
                0.65d,
                0.60d,
                1.25d);
        }

        private static void AdvanceFully(RunSession session, double deltaTime)
        {
            session.Advance(deltaTime);
            DrainBacklog(session);
        }

        private static VolleyIntent FindLastVolley(
            IReadOnlyList<RunSessionEvent> events)
        {
            for (var index = events.Count - 1; index >= 0; index--)
            {
                if (events[index].Volley.HasValue)
                {
                    return events[index].Volley.Value;
                }
            }

            Assert.Fail("Expected a volley event.");
            return default;
        }

        private static RunEnemySnapshot FindEnemy(
            RunSessionSnapshot snapshot,
            string id)
        {
            for (var index = 0; index < snapshot.Enemies.Count; index++)
            {
                if (snapshot.Enemies[index].Id == id)
                {
                    return snapshot.Enemies[index];
                }
            }

            Assert.Fail("Expected enemy " + id + ".");
            return null;
        }

        private static RunEnemySnapshot TryFirstAliveNormal(
            RunSessionSnapshot snapshot)
        {
            for (var index = 0; index < snapshot.Enemies.Count; index++)
            {
                var enemy = snapshot.Enemies[index];
                if (enemy.Kind == EnemyKind.Normal && enemy.IsAlive)
                {
                    return enemy;
                }
            }

            return null;
        }

        private static void DrainBacklog(RunSession session)
        {
            var guard = 0;
            while (session.Snapshot.PendingTime >= RunSession.FixedStepSeconds)
            {
                session.Advance(0d);
                if (++guard > 100000)
                {
                    Assert.Fail("Fixed-step backlog did not drain.");
                }
            }
        }

        private static void AssertSnapshotsEqual(
            RunSessionSnapshot expected,
            RunSessionSnapshot actual)
        {
            Assert.That(actual.SequenceId, Is.EqualTo(expected.SequenceId));
            Assert.That(actual.LastEventSequenceId,
                Is.EqualTo(expected.LastEventSequenceId));
            Assert.That(actual.Phase, Is.EqualTo(expected.Phase));
            Assert.That(actual.ElapsedTime,
                Is.EqualTo(expected.ElapsedTime).Within(0.000000001d));
            Assert.That(actual.ScheduledTime,
                Is.EqualTo(expected.ScheduledTime).Within(0.000000001d));
            Assert.That(actual.PendingTime,
                Is.EqualTo(expected.PendingTime).Within(0.000000001d));
            Assert.That(actual.Attack, Is.EqualTo(expected.Attack));
            Assert.That(actual.PeopleCount, Is.EqualTo(expected.PeopleCount));
            Assert.That(actual.FireRate,
                Is.EqualTo(expected.FireRate).Within(0.000000001d));
            Assert.That(actual.RightLane.SpawnedRowCount,
                Is.EqualTo(expected.RightLane.SpawnedRowCount));
            Assert.That(actual.RightLane.AliveEnemyCount,
                Is.EqualTo(expected.RightLane.AliveEnemyCount));
        }

        private static string[] EventSignatures(IReadOnlyList<RunSessionEvent> events)
        {
            var signatures = new string[events.Count];
            for (var index = 0; index < events.Count; index++)
            {
                signatures[index] = events[index].ToString();
            }

            return signatures;
        }

        private static RunSessionEventKind[] SelectKinds(
            IReadOnlyList<RunSessionEvent> events,
            params RunSessionEventKind[] selected)
        {
            var set = new HashSet<RunSessionEventKind>(selected);
            var result = new List<RunSessionEventKind>();
            for (var index = 0; index < events.Count; index++)
            {
                if (set.Contains(events[index].Kind))
                {
                    result.Add(events[index].Kind);
                }
            }

            return result.ToArray();
        }

        private sealed class Fixture
        {
            public Fixture(RunSession session, CountingRepository repository)
            {
                Session = session;
                Repository = repository;
            }

            public RunSession Session { get; }

            public CountingRepository Repository { get; }
        }

        private sealed class ArbitrationFixture
        {
            public ArbitrationFixture(
                RunSession session,
                CountingRepository repository,
                EnemyFormationController formation)
            {
                Session = session;
                Repository = repository;
                Formation = formation;
            }

            public RunSession Session { get; }
            public CountingRepository Repository { get; }
            public EnemyFormationController Formation { get; }
        }

        private sealed class CountingRepository : IProgressRepository
        {
            private PlayerProgress progress = new PlayerProgress();

            public string ActiveSessionId { get; private set; }

            public bool ActiveSessionResolved { get; private set; }

            public int ResolvedSaveCount { get; private set; }

            public PlayerProgress Load()
            {
                return progress;
            }

            public void Save(
                PlayerProgress nextProgress,
                string activeSessionId,
                bool resolved)
            {
                progress = nextProgress;
                ActiveSessionId = activeSessionId;
                ActiveSessionResolved = resolved;
                if (resolved)
                {
                    ResolvedSaveCount++;
                }
            }
        }
    }
}
