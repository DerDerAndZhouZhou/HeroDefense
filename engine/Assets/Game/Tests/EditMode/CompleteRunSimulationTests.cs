using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;
using GuardBridge.Core.Session;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class CompleteRunSimulationTests
    {
        private const int SamplesPerProfile = 64;
        private const int ProfileCount = 4;

        [Test]
        public void DeterministicMatrix_256RecipesStayLegalImmutableAndIdempotent()
        {
            var generator = new RunGenerator(
                ContentPoolCatalog.CreateFoundationDefault());
            var sampled = 0;

            for (var profileIndex = 0;
                 profileIndex < ProfileCount;
                 profileIndex++)
            {
                for (var seedIndex = 0;
                     seedIndex < SamplesPerProfile;
                     seedIndex++)
                {
                    var progress = CreateProfile(profileIndex);
                    var saveId = "task8-" + profileIndex + "-" + seedIndex;
                    var recipe = generator.Generate(
                        saveId,
                        "task8-matrix-1",
                        progress);
                    var summary = recipe.ToDeterministicSummary();
                    var configuration = ConfigurationSummary(recipe);

                    Assert.That(recipe.PredictedDurationSeconds,
                        Is.InRange(70, 90), saveId);
                    Assert.That(recipe.Finale.Kind,
                        Is.EqualTo(RunEventKind.FinaleBoss), saveId);
                    Assert.That(CountFinales(recipe), Is.EqualTo(1), saveId);
                    AssertGateScheduleWaitsForNaturalClear(recipe, saveId);

                    var regenerated = generator.Generate(
                        saveId,
                        "task8-matrix-1",
                        CreateProfile(profileIndex));
                    Assert.That(regenerated.Seed, Is.EqualTo(recipe.Seed), saveId);
                    Assert.That(regenerated.ToDeterministicSummary(),
                        Is.EqualTo(summary), saveId);

                    progress.BeginChallenge();
                    progress.RecordResult(profileIndex == 3
                        ? RunOutcome.Win
                        : RunOutcome.Fail);
                    Assert.That(recipe.ToDeterministicSummary(),
                        Is.EqualTo(summary), saveId + " recipe drifted");
                    Assert.That(ConfigurationSummary(recipe),
                        Is.EqualTo(configuration), saveId + " config drifted");

                    var repository = new MatrixRepository();
                    var service = new RunProgressService(repository);
                    var sessionId = saveId + "-session";
                    service.Begin(sessionId);
                    service.Begin(sessionId);
                    service.Complete(sessionId);
                    service.Complete(sessionId);
                    service.Fail(sessionId);
                    var completed = repository.Load();
                    Assert.That(completed.ChallengeCount, Is.EqualTo(1), saveId);
                    Assert.That(completed.ClearCount, Is.EqualTo(1), saveId);
                    Assert.That(completed.RecentResults,
                        Is.EqualTo(new[] { RunOutcome.Win }), saveId);
                    Assert.That(repository.ResolvedSaveCount,
                        Is.EqualTo(1), saveId);
                    sampled++;
                }
            }

            Assert.That(sampled,
                Is.EqualTo(SamplesPerProfile * ProfileCount));
        }

        [Test]
        public void FixedStep_60Hz30HzAndIrregularHitchesHaveIdenticalTerminalSummary()
        {
            var sixty = Simulate(new[] { 1d / 60d }, "60hz");
            var thirty = Simulate(new[] { 1d / 30d }, "30hz");
            var irregular = Simulate(
                new[] { 0.005d, 0.011d, 0.047d, 0.12d, 0.003d, 0.20d },
                "irregular");

            AssertSuccessfulMaximumFireRun(sixty);
            AssertSuccessfulMaximumFireRun(thirty);
            AssertSuccessfulMaximumFireRun(irregular);
            Assert.That(thirty.LogicalSummary, Is.EqualTo(sixty.LogicalSummary));
            Assert.That(irregular.LogicalSummary, Is.EqualTo(sixty.LogicalSummary));
            Assert.That(thirty.EventSignatures, Is.EqualTo(sixty.EventSignatures));
            Assert.That(irregular.EventSignatures, Is.EqualTo(sixty.EventSignatures));
        }

        private static SimulationResult Simulate(
            IReadOnlyList<double> frameDeltas,
            string sessionId)
        {
            var fixture = CreateStressFixture(sessionId);
            var session = fixture.Session;
            var eventSignatures = new List<string>();
            var volleyIds = new HashSet<long>();
            var requestedIntents = new List<VolleyIntent>();
            var spawnedProjectilesPerVolley = new Dictionary<long, int>();
            var volleyCount = 0;
            var gateVolleyCount = 0;
            var gateAppliedMagnitude = -1;

            session.Begin();
            session.SelectBranch(CombatBranch.Right);
            DrainEvents(
                session,
                eventSignatures,
                volleyIds,
                requestedIntents,
                spawnedProjectilesPerVolley,
                ref volleyCount,
                ref gateVolleyCount,
                ref gateAppliedMagnitude);

            var frame = 0;
            while (!session.Snapshot.Result.HasValue && frame < 20000)
            {
                session.Advance(frameDeltas[frame % frameDeltas.Count]);
                DrainEvents(
                    session,
                    eventSignatures,
                    volleyIds,
                    requestedIntents,
                    spawnedProjectilesPerVolley,
                    ref volleyCount,
                    ref gateVolleyCount,
                    ref gateAppliedMagnitude);
                frame++;
            }

            Assert.That(frame, Is.LessThan(20000), sessionId);
            var snapshot = session.Snapshot;
            var deadNormalEnemies = 0;
            for (var index = 0; index < snapshot.Enemies.Count; index++)
            {
                var enemy = snapshot.Enemies[index];
                if (enemy.Kind == EnemyKind.Normal && !enemy.IsAlive)
                {
                    deadNormalEnemies++;
                }
            }

            var fullySpawnedVolleyIds = new HashSet<long>();
            for (var index = 0; index < requestedIntents.Count; index++)
            {
                var intent = requestedIntents[index];
                Assert.That(spawnedProjectilesPerVolley.TryGetValue(
                        intent.Id, out var projectileCount), Is.True,
                    "RunSession dropped requested volley " + intent.Id);
                Assert.That(projectileCount,
                    Is.EqualTo(BranchSlotLayout.RequiredSlotCount),
                    "RunSession did not spawn a complete eight-slot volley " + intent.Id);
                Assert.That(fullySpawnedVolleyIds.Add(intent.Id),
                    Is.True,
                    "Spawned volley was observed twice " + intent.Id);
            }

            var summary = string.Join("|", new[]
            {
                snapshot.Phase.ToString(),
                snapshot.Result.HasValue
                    ? snapshot.Result.Value.ToString()
                    : string.Empty,
                snapshot.ScheduledTime.ToString("0.000000000", CultureInfo.InvariantCulture),
                snapshot.Attack.ToString(CultureInfo.InvariantCulture),
                snapshot.PeopleCount.ToString(CultureInfo.InvariantCulture),
                snapshot.FireRate.ToString("0.000000", CultureInfo.InvariantCulture),
                snapshot.EnemyRows.Count.ToString(CultureInfo.InvariantCulture),
                deadNormalEnemies.ToString(CultureInfo.InvariantCulture),
                gateAppliedMagnitude.ToString(CultureInfo.InvariantCulture),
                volleyCount.ToString(CultureInfo.InvariantCulture)
            });
            return new SimulationResult(
                snapshot,
                summary,
                eventSignatures.ToArray(),
                volleyIds.Count,
                fullySpawnedVolleyIds.Count,
                volleyCount,
                gateVolleyCount,
                gateAppliedMagnitude,
                deadNormalEnemies,
                fixture.Repository);
        }

        private static void DrainEvents(
            RunSession session,
            ICollection<string> signatures,
            ISet<long> volleyIds,
            ICollection<VolleyIntent> requestedIntents,
            IDictionary<long, int> spawnedProjectilesPerVolley,
            ref int volleyCount,
            ref int gateVolleyCount,
            ref int gateAppliedMagnitude)
        {
            var events = session.DrainEvents();
            for (var index = 0; index < events.Count; index++)
            {
                var domainEvent = events[index];
                signatures.Add(domainEvent.ToString());
                if (domainEvent.Kind == RunSessionEventKind.VolleyRequested &&
                    domainEvent.Volley.HasValue)
                {
                    volleyCount++;
                    requestedIntents.Add(domainEvent.Volley.Value);
                    Assert.That(volleyIds.Add(domainEvent.Volley.Value.Id),
                        Is.True,
                        "Duplicate volley id " + domainEvent.Volley.Value.Id);
                    if (domainEvent.ContentId == "safe_gate")
                    {
                        gateVolleyCount++;
                    }
                }

                if (domainEvent.Kind == RunSessionEventKind.ProjectileSpawned &&
                    domainEvent.Volley.HasValue)
                {
                    var volleyId = domainEvent.Volley.Value.Id;
                    spawnedProjectilesPerVolley.TryGetValue(
                        volleyId, out var projectileCount);
                    spawnedProjectilesPerVolley[volleyId] = projectileCount + 1;
                }

                if (domainEvent.Kind == RunSessionEventKind.GateApplied)
                {
                    gateAppliedMagnitude = domainEvent.Magnitude;
                }
            }
        }

        private static void AssertSuccessfulMaximumFireRun(
            SimulationResult result)
        {
            Assert.That(result.Snapshot.Phase,
                Is.EqualTo(GameFlowPhase.ResultWin));
            Assert.That(result.Snapshot.Result, Is.EqualTo(RunOutcome.Win));
            Assert.That(result.Snapshot.PeopleCount, Is.EqualTo(2));
            Assert.That(result.Snapshot.FireRate,
                Is.EqualTo(9.6d).Within(0.000001d));
            Assert.That(result.Snapshot.EnemyRows.Count, Is.EqualTo(4));
            Assert.That(result.DeadNormalEnemies,
                Is.EqualTo(RightLaneDirector.RowsPerBatch *
                    RightLaneDirector.EnemiesPerRow));
            Assert.That(result.UniqueVolleyCount, Is.EqualTo(result.VolleyCount));
            Assert.That(result.AlreadyResolvedUniqueVolleyCount,
                Is.EqualTo(result.UniqueVolleyCount),
                "Every requested volley must spawn a complete projectile set.");
            Assert.That(result.GateVolleyCount, Is.GreaterThan(0));
            Assert.That(result.GateAppliedMagnitude,
                Is.EqualTo(Math.Min(
                    120,
                    result.GateVolleyCount * BranchSlotLayout.RequiredSlotCount)),
                "Every independent gate projectile must increment the gate exactly once.");
            Assert.That(result.Repository.ResolvedSaveCount, Is.EqualTo(1));
            Assert.That(result.Repository.Load().ChallengeCount, Is.EqualTo(1));
            Assert.That(result.Repository.Load().ClearCount, Is.EqualTo(1));
        }

        private static StressFixture CreateStressFixture(string sessionId)
        {
            var context = RunContext.CreateDefault();
            var effects = BuffEffectPipeline.CreateDefault(context);
            var formation = new EnemyFormationController(0.55d, 8);
            var gate = new BuffGateController(new BuffGateConfig(0, 120));
            var obstacles = new ObstacleQueueController(
                new[] { new ObstacleDefinition("stress-sink", 999999, "sink") },
                1d);
            var left = new LeftLaneController(
                obstacles,
                effects,
                0.45d,
                "reward_fire_rate",
                0);
            var enemy = RunContentCatalog.CreateCard(
                RunEventKind.EnemyEncounter,
                "safe_enemy",
                10,
                0,
                10,
                1d);
            var gateCard = RunContentCatalog.CreateCard(
                RunEventKind.BuffGate,
                "safe_gate",
                0,
                5,
                18,
                1d);
            var boss = RunContentCatalog.CreateCard(
                RunEventKind.FinaleBoss,
                "safe_boss",
                20,
                0,
                61,
                1d);
            var recipe = new RunRecipe(
                8080,
                1d,
                70,
                40,
                5,
                new[]
                {
                    new RopeBuffChoice("attack_x2", "people_plus_1"),
                    new RopeBuffChoice("attack_x2", "people_plus_1"),
                    new RopeBuffChoice("attack_x2", "attack_plus_2")
                },
                new[] { enemy, gateCard },
                boss,
                false);
            var right = new RightLaneDirector(
                new[] { enemy, gateCard, boss },
                context,
                formation,
                gate);
            var repository = new MatrixRepository();
            var attacks = new LaneAttackSystem(
                BranchSlotLayout.CreateEightSlots(),
                obstacles,
                formation,
                gate,
                context);
            var session = new RunSession(
                sessionId,
                recipe,
                context,
                effects,
                left,
                right,
                attacks,
                CreateProjectileSimulation(obstacles, formation, gate),
                new RunProgressService(repository));
            return new StressFixture(session, attacks, repository);
        }

        private static PlayerProgress CreateProfile(int profileIndex)
        {
            switch (profileIndex)
            {
                case 0:
                    return new PlayerProgress();
                case 1:
                    return new PlayerProgress(
                        8,
                        1,
                        new[]
                        {
                            RunOutcome.Fail,
                            RunOutcome.Fail,
                            RunOutcome.Fail,
                            RunOutcome.Fail,
                            RunOutcome.Fail
                        });
                case 2:
                    return new PlayerProgress(
                        12,
                        6,
                        new[]
                        {
                            RunOutcome.Fail,
                            RunOutcome.Win,
                            RunOutcome.Fail,
                            RunOutcome.Win,
                            RunOutcome.Fail
                        });
                case 3:
                    return new PlayerProgress(
                        8,
                        8,
                        new[]
                        {
                            RunOutcome.Win,
                            RunOutcome.Win,
                            RunOutcome.Win,
                            RunOutcome.Win,
                            RunOutcome.Win
                        });
                default:
                    throw new ArgumentOutOfRangeException(nameof(profileIndex));
            }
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

        private static int CountFinales(RunRecipe recipe)
        {
            var count = recipe.Finale.Kind == RunEventKind.FinaleBoss ? 1 : 0;
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                if (recipe.BridgeEvents[index].Kind == RunEventKind.FinaleBoss)
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssertGateScheduleWaitsForNaturalClear(
            RunRecipe recipe,
            string sample)
        {
            var hasPrecedingEnemy = false;
            var precedingEnemyNaturalClear = 0;
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                var card = recipe.BridgeEvents[index];
                if (card.Kind == RunEventKind.EnemyEncounter)
                {
                    hasPrecedingEnemy = true;
                    precedingEnemyNaturalClear =
                        card.ScheduledStartSeconds + card.DurationSeconds;
                }
                else if (card.Kind == RunEventKind.BuffGate)
                {
                    Assert.That(hasPrecedingEnemy, Is.True, sample);
                    Assert.That(card.ScheduledStartSeconds,
                        Is.GreaterThanOrEqualTo(precedingEnemyNaturalClear),
                        sample);
                }
            }
        }

        private static string ConfigurationSummary(RunRecipe recipe)
        {
            var builder = new StringBuilder();
            builder.Append(recipe.Difficulty.ToString(
                "0.000000",
                CultureInfo.InvariantCulture));
            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                AppendConfiguration(builder, recipe.BridgeEvents[index]);
            }

            AppendConfiguration(builder, recipe.Finale);
            return builder.ToString();
        }

        private static void AppendConfiguration(
            StringBuilder builder,
            RunEventCard card)
        {
            builder.Append('|').Append(card.ContentId)
                .Append(':').Append(card.HitPoints)
                .Append(':').Append(card.Speed.ToString(
                    "0.000000",
                    CultureInfo.InvariantCulture))
                .Append(':').Append(card.RowCount)
                .Append(':').Append(card.RewardOrEffectId);
        }

        private sealed class StressFixture
        {
            public StressFixture(
                RunSession session,
                LaneAttackSystem attacks,
                MatrixRepository repository)
            {
                Session = session;
                Attacks = attacks;
                Repository = repository;
            }

            public RunSession Session { get; }

            public LaneAttackSystem Attacks { get; }

            public MatrixRepository Repository { get; }
        }

        private sealed class SimulationResult
        {
            public SimulationResult(
                RunSessionSnapshot snapshot,
                string logicalSummary,
                string[] eventSignatures,
                int uniqueVolleyCount,
                int alreadyResolvedUniqueVolleyCount,
                int volleyCount,
                int gateVolleyCount,
                int gateAppliedMagnitude,
                int deadNormalEnemies,
                MatrixRepository repository)
            {
                Snapshot = snapshot;
                LogicalSummary = logicalSummary;
                EventSignatures = eventSignatures;
                UniqueVolleyCount = uniqueVolleyCount;
                AlreadyResolvedUniqueVolleyCount =
                    alreadyResolvedUniqueVolleyCount;
                VolleyCount = volleyCount;
                GateVolleyCount = gateVolleyCount;
                GateAppliedMagnitude = gateAppliedMagnitude;
                DeadNormalEnemies = deadNormalEnemies;
                Repository = repository;
            }

            public RunSessionSnapshot Snapshot { get; }
            public string LogicalSummary { get; }
            public string[] EventSignatures { get; }
            public int UniqueVolleyCount { get; }
            public int AlreadyResolvedUniqueVolleyCount { get; }
            public int VolleyCount { get; }
            public int GateVolleyCount { get; }
            public int GateAppliedMagnitude { get; }
            public int DeadNormalEnemies { get; }
            public MatrixRepository Repository { get; }
        }

        private sealed class MatrixRepository : IProgressRepository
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
