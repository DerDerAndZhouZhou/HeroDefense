using System.Collections.Generic;
using System.Linq;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Pathing;
using GuardBridge.Core.Progress;
using NUnit.Framework;

namespace GuardBridge.Tests.EditMode
{
    public sealed class RightLaneDirectorTests
    {
        [Test]
        public void SpawnSpecs_UseTypedCardHealthSpeedRowsAndContent()
        {
            var card = RunContentCatalog.CreateCard(
                RunEventKind.EnemyEncounter,
                "enemy_mixed",
                99,
                0,
                0,
                1.21d);
            var fixture = CreateFixture(card);

            var first = fixture.Director.SpawnNextRow();
            var second = fixture.Director.SpawnNextRow();

            Assert.That(first[0].MaximumHealth, Is.EqualTo(card.HitPoints));
            Assert.That(first[0].Spec.ForwardSpeed,
                Is.EqualTo(card.Speed * 0.1d).Within(0.0000001d));
            Assert.That(first[0].Spec.ArchetypeId, Is.EqualTo(card.ContentId));
            Assert.That(second[0].Spec.StartProgress - first[0].Spec.StartProgress,
                Is.EqualTo(0.09d).Within(0.0000001d));
        }

        [Test]
        public void BossSpec_UsesTypedCardHealthSpeedAndContent()
        {
            var card = Boss();
            var fixture = CreateFixture(card);
            var boss = fixture.Formation.Enemies.Single(enemy => enemy.IsAlive);

            Assert.That(boss.MaximumHealth, Is.EqualTo(card.HitPoints));
            Assert.That(boss.Spec.ForwardSpeed,
                Is.EqualTo(card.Speed * 0.1d).Within(0.0000001d));
            Assert.That(boss.Spec.ArchetypeId, Is.EqualTo(card.ContentId));
        }

        [Test]
        public void GateEvent_StopsNewRows_PreservesLivingEnemies_AndAppearsOnlyAfterClear()
        {
            var fixture = CreateFixture(EnemyBatch(), BuffGate(), EnemyBatch());
            fixture.SpawnAllRows();

            fixture.Director.RequestNextEvent();

            Assert.That(fixture.Director.CanSpawnRows, Is.False);
            Assert.That(fixture.Director.AliveEnemyCount, Is.EqualTo(32));
            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.GatePending));

            fixture.KillAllLivingEnemies();

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.GateApproaching));
            Assert.That(fixture.Gate.State, Is.EqualTo(BuffGateState.GateApproaching));
        }

        [Test]
        public void FourRows_ContainEightEnemiesEach_AndFrontRowsStayAhead()
        {
            var fixture = CreateFixture(EnemyBatch());

            fixture.SpawnAllRows();
            fixture.Director.Step(1d, 0d);

            Assert.That(fixture.Director.SpawnedRows.Count, Is.EqualTo(4));
            Assert.That(fixture.Director.SpawnedRows.Select(row => row.Count),
                Is.All.EqualTo(8));
            Assert.That(fixture.Director.AliveEnemyCount, Is.EqualTo(32));
            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.BatchActive));
            for (var row = 1; row < fixture.Director.SpawnedRows.Count; row++)
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    Assert.That(
                        fixture.Director.SpawnedRows[row - 1][slot].Progress,
                        Is.LessThan(fixture.Director.SpawnedRows[row][slot].Progress));
                }
            }
        }

        [Test]
        public void DirectorRows_UseCanonicalSlots_AndZeroPenetrationHitsOnlyFrontEight()
        {
            var fixture = CreateFixture(EnemyBatch());
            var front = fixture.Director.SpawnNextRow();
            var back = fixture.Director.SpawnNextRow();
            var layout = BranchSlotLayout.CreateEightSlots();
            var obstacles = new ObstacleQueueController(
                new[]
                {
                    new ObstacleDefinition("rock-1", 100, "reward-1"),
                    new ObstacleDefinition("rock-2", 100, "reward-2"),
                    new ObstacleDefinition("rock-3", 100, "reward-3")
                },
                1d);
            var attackSystem = new LaneAttackSystem(
                layout,
                obstacles,
                fixture.Formation,
                fixture.Gate,
                3,
                0);

            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(front[slot].X,
                    Is.EqualTo(layout.Coordinates[slot]).Within(0.000001d));
                Assert.That(back[slot].X,
                    Is.EqualTo(layout.Coordinates[slot]).Within(0.000001d));
            }

            var result = attackSystem.Resolve(
                attackSystem.Emit(0.1d, CombatBranch.Right, 7));

            Assert.That(result.DamagedTargetCount, Is.EqualTo(8));
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                Assert.That(front[slot].CurrentHealth,
                    Is.EqualTo(front[slot].MaximumHealth - 3));
                Assert.That(back[slot].CurrentHealth,
                    Is.EqualTo(back[slot].MaximumHealth));
            }
        }

        [Test]
        public void Gate_UsesExplicitApproachChargeResolvePhases_ThenResumesRecipe()
        {
            var fixture = CreateFixture(BuffGate(), EnemyBatch());

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.GateApproaching));
            fixture.Director.BeginGateCharging();
            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.GateCharging));

            fixture.Director.ResolveGate(BridgeSegment.RightBranch);
            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.GateResolved));

            fixture.Director.RequestNextEvent();
            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.BatchSpawning));
            Assert.That(fixture.Director.CanSpawnRows, Is.True);
            Assert.That(fixture.Gate.State, Is.EqualTo(BuffGateState.EnemyActive));
        }

        [Test]
        public void ExhaustedRecipeAfterFinalGate_RejectsAdvanceWithoutMutatingState()
        {
            var fixture = CreateFixture(BuffGate());
            fixture.Director.BeginGateCharging();
            fixture.Director.ResolveGate(BridgeSegment.RightBranch);
            var recipeIndex = fixture.Director.RecipeIndex;
            var gateValue = fixture.Gate.CurrentValue;
            var resolution = fixture.Gate.Resolution;

            Assert.Throws<System.InvalidOperationException>(() =>
                fixture.Director.RequestNextEvent());

            Assert.That(fixture.Director.RecipeIndex, Is.EqualTo(recipeIndex));
            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.GateResolved));
            Assert.That(fixture.Gate.State, Is.EqualTo(BuffGateState.GateResolved));
            Assert.That(fixture.Gate.CurrentValue, Is.EqualTo(gateValue));
            Assert.That(fixture.Gate.Resolution, Is.EqualTo(resolution));
        }

        [Test]
        public void GateAbsorbsEachLogicalVolleyOnce_AndCapsAtMaximum()
        {
            var gate = new BuffGateController(new BuffGateConfig(2, 4));
            gate.RequestGateEvent(0);
            gate.BeginCharging();

            Assert.That(gate.TryAbsorbVolley(101), Is.True);
            Assert.That(gate.TryAbsorbVolley(101), Is.True);
            Assert.That(gate.CurrentValue, Is.EqualTo(3));

            Assert.That(gate.TryAbsorbVolley(102), Is.True);
            Assert.That(gate.TryAbsorbVolley(103), Is.True);
            Assert.That(gate.CurrentValue, Is.EqualTo(4));
        }

        [Test]
        public void BossWaitsForNormalClear_ThenSpawnsAsSingleLivingEntity()
        {
            var fixture = CreateFixture(EnemyBatch(), Boss());
            fixture.SpawnAllRows();

            fixture.Director.RequestNextEvent();

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.BossPending));
            Assert.That(fixture.Formation.Enemies.Count(enemy =>
                enemy.IsAlive && enemy.Kind == EnemyKind.Boss), Is.Zero);

            fixture.KillAllLivingEnemies();

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.BossActive));
            Assert.That(fixture.Formation.Enemies.Count(enemy => enemy.IsAlive), Is.EqualTo(1));
            Assert.That(fixture.Formation.Enemies.Single(enemy => enemy.IsAlive).Kind,
                Is.EqualTo(EnemyKind.Boss));
        }

        [Test]
        public void EnemyContact_LatchesFailureExactlyOnce()
        {
            var fixture = CreateFixture(EnemyBatch());
            fixture.Director.SpawnNextRow();
            var outcomeEvents = new List<RunOutcome>();
            fixture.Director.OutcomeLatched += outcomeEvents.Add;

            fixture.Director.Step(100d, 0d);
            fixture.Director.Step(100d, 0d);

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.Failed));
            Assert.That(fixture.Director.Outcome, Is.EqualTo(RunOutcome.Fail));
            Assert.That(outcomeEvents, Is.EqualTo(new[] { RunOutcome.Fail }));
        }

        [Test]
        public void BossDeath_LatchesWinExactlyOnce()
        {
            var fixture = CreateFixture(Boss());
            var outcomeEvents = new List<RunOutcome>();
            fixture.Director.OutcomeLatched += outcomeEvents.Add;
            var boss = fixture.Formation.Enemies.Single(enemy => enemy.IsAlive);

            fixture.Director.ApplyDamage(boss.Id, boss.MaximumHealth);
            fixture.Director.ApplyDamage(boss.Id, 1);

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.Won));
            Assert.That(fixture.Director.Outcome, Is.EqualTo(RunOutcome.Win));
            Assert.That(outcomeEvents, Is.EqualTo(new[] { RunOutcome.Win }));
        }

        [Test]
        public void BossContact_LatchesFailureExactlyOnce()
        {
            var fixture = CreateFixture(Boss());
            var outcomeEvents = new List<RunOutcome>();
            fixture.Director.OutcomeLatched += outcomeEvents.Add;

            fixture.Director.Step(100d, 0d);
            fixture.Director.Step(100d, 0d);

            Assert.That(fixture.Director.Phase, Is.EqualTo(RightLanePhase.Failed));
            Assert.That(fixture.Director.Outcome, Is.EqualTo(RunOutcome.Fail));
            Assert.That(outcomeEvents, Is.EqualTo(new[] { RunOutcome.Fail }));
        }

        private static Fixture CreateFixture(params RunEventCard[] events)
        {
            var formation = new EnemyFormationController(0.4d, 8);
            var gate = new BuffGateController(new BuffGateConfig(0, 10));
            var director = new RightLaneDirector(
                events,
                RunContext.CreateDefault(),
                formation,
                gate);
            director.RequestNextEvent();
            return new Fixture(director, formation, gate);
        }

        private static RunEventCard EnemyBatch()
        {
            return RunContentCatalog.CreateCard(
                RunEventKind.EnemyEncounter,
                "enemy_basic",
                10,
                0,
                0,
                1d);
        }

        private static RunEventCard BuffGate()
        {
            return RunContentCatalog.CreateCard(
                RunEventKind.BuffGate,
                "gate_damage",
                0,
                1,
                0,
                1d);
        }

        private static RunEventCard Boss()
        {
            return RunContentCatalog.CreateCard(
                RunEventKind.FinaleBoss,
                "boss_warden",
                20,
                0,
                0,
                1d);
        }

        private sealed class Fixture
        {
            public Fixture(
                RightLaneDirector director,
                EnemyFormationController formation,
                BuffGateController gate)
            {
                Director = director;
                Formation = formation;
                Gate = gate;
            }

            public RightLaneDirector Director { get; }

            public EnemyFormationController Formation { get; }

            public BuffGateController Gate { get; }

            public void SpawnAllRows()
            {
                while (Director.CanSpawnRows)
                {
                    Director.SpawnNextRow();
                }
            }

            public void KillAllLivingEnemies()
            {
                var living = Formation.Enemies.Where(enemy => enemy.IsAlive).ToArray();
                for (var index = 0; index < living.Length; index++)
                {
                    Director.ApplyDamage(living[index].Id, living[index].MaximumHealth);
                }
            }
        }
    }
}
