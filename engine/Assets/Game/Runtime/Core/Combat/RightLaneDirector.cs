using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Pathing;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Combat
{
    public enum RightLanePhase
    {
        BatchSpawning,
        BatchActive,
        BatchCleared,
        GatePending,
        GateApproaching,
        GateCharging,
        GateResolved,
        BossPending,
        BossActive,
        Won,
        Failed
    }

    public sealed class RightLaneDirector
    {
        public const int RowsPerBatch = 4;
        public const int EnemiesPerRow = 8;

        private readonly ReadOnlyCollection<RunEventCard> _events;
        private readonly RunContext _context;
        private readonly EnemyFormationController _formation;
        private readonly BuffGateController _gate;
        private readonly BranchSlotLayout _slotLayout;
        private readonly List<IReadOnlyList<EnemyState>> _spawnedRows =
            new List<IReadOnlyList<EnemyState>>();
        private int _recipeIndex = -1;
        private int _rowsSpawnedInBatch;
        private int _spawnSequence;
        private RunOutcome? _outcome;

        public RightLaneDirector(
            IEnumerable<RunEventCard> events,
            RunContext context,
            EnemyFormationController formation,
            BuffGateController gate)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            _context = context ?? throw new ArgumentNullException(nameof(context));
            _formation = formation ?? throw new ArgumentNullException(nameof(formation));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _slotLayout = BranchSlotLayout.CreateEightSlots();

            if (_formation.NormalRowSize != EnemiesPerRow)
            {
                throw new ArgumentException(
                    "The right lane requires exactly eight enemies per normal row.",
                    nameof(formation));
            }

            var orderedEvents = new List<RunEventCard>(events);
            for (var index = 0; index < orderedEvents.Count; index++)
            {
                if (orderedEvents[index] == null)
                {
                    throw new ArgumentException("Recipe events cannot contain null.", nameof(events));
                }

                var kind = orderedEvents[index].Kind;
                if (kind != RunEventKind.EnemyEncounter &&
                    kind != RunEventKind.BuffGate &&
                    kind != RunEventKind.FinaleBoss)
                {
                    throw new ArgumentException(
                        "The right lane recipe contains an unsupported event: " + kind,
                        nameof(events));
                }
            }

            _events = orderedEvents.AsReadOnly();
            SpawnedRows = _spawnedRows.AsReadOnly();
            Phase = RightLanePhase.BatchCleared;
        }

        public event Action<IReadOnlyList<EnemyState>> NormalRowSpawned;

        public event Action GateRequested;

        public event Action<EnemyState> BossSpawned;

        public event Action<RunOutcome> OutcomeLatched;

        public RightLanePhase Phase { get; private set; }

        public RunOutcome? Outcome => _outcome;

        public int RecipeIndex => _recipeIndex;

        public int AliveEnemyCount => _formation.AliveEnemyCount;

        public bool CanSpawnRows =>
            _outcome == null &&
            Phase == RightLanePhase.BatchSpawning &&
            _rowsSpawnedInBatch < RowsPerBatch &&
            _gate.CanSpawnEnemies;

        public IReadOnlyList<IReadOnlyList<EnemyState>> SpawnedRows { get; }

        public RightLaneSnapshot Snapshot => new RightLaneSnapshot(
            Phase,
            _recipeIndex,
            CurrentEvent == null ? (RunEventKind?)null : CurrentEvent.Kind,
            _spawnedRows.Count,
            AliveEnemyCount,
            CanSpawnRows,
            _gate.CurrentValue,
            _outcome);

        private RunEventCard CurrentEvent =>
            _recipeIndex >= 0 && _recipeIndex < _events.Count
                ? _events[_recipeIndex]
                : null;

        public void RequestNextEvent()
        {
            EnsureRunActive();

            if (Phase == RightLanePhase.BatchSpawning ||
                Phase == RightLanePhase.GatePending ||
                Phase == RightLanePhase.GateApproaching ||
                Phase == RightLanePhase.GateCharging ||
                Phase == RightLanePhase.BossPending ||
                Phase == RightLanePhase.BossActive)
            {
                throw new InvalidOperationException(
                    "The current right-lane event is not ready to advance.");
            }

            var nextIndex = _recipeIndex + 1;
            if (nextIndex >= _events.Count)
            {
                throw new InvalidOperationException("The right-lane recipe is exhausted.");
            }

            var nextEvent = _events[nextIndex];
            if (nextEvent.Kind == RunEventKind.EnemyEncounter && AliveEnemyCount != 0)
            {
                throw new InvalidOperationException(
                    "A new enemy batch cannot start before the previous batch clears.");
            }

            if (Phase == RightLanePhase.GateResolved)
            {
                _gate.CompleteResolution();
            }

            _recipeIndex = nextIndex;
            switch (nextEvent.Kind)
            {
                case RunEventKind.EnemyEncounter:
                    _rowsSpawnedInBatch = 0;
                    Phase = RightLanePhase.BatchSpawning;
                    break;
                case RunEventKind.BuffGate:
                    _gate.RequestGateEvent(AliveEnemyCount);
                    Phase = _gate.State == BuffGateState.GatePending
                        ? RightLanePhase.GatePending
                        : RightLanePhase.GateApproaching;
                    GateRequested?.Invoke();
                    break;
                case RunEventKind.FinaleBoss:
                    Phase = RightLanePhase.BossPending;
                    PromoteBossWhenClear();
                    break;
            }
        }

        public IReadOnlyList<EnemyState> SpawnNextRow()
        {
            if (!CanSpawnRows)
            {
                throw new InvalidOperationException("A normal row cannot spawn in the current phase.");
            }

            var card = CurrentEvent;
            var specs = new List<EnemySpawnSpec>(EnemiesPerRow);
            for (var slot = 0; slot < EnemiesPerRow; slot++)
            {
                specs.Add(CreateNormalSpec(card, _rowsSpawnedInBatch, slot));
            }

            var firstEnemyIndex = _formation.Enemies.Count;
            _formation.SpawnNormalRow(specs);

            var row = new List<EnemyState>(EnemiesPerRow);
            for (var index = firstEnemyIndex; index < _formation.Enemies.Count; index++)
            {
                row.Add(_formation.Enemies[index]);
            }

            var readOnlyRow = row.AsReadOnly();
            _spawnedRows.Add(readOnlyRow);
            _rowsSpawnedInBatch++;
            if (_rowsSpawnedInBatch == RowsPerBatch)
            {
                Phase = RightLanePhase.BatchActive;
            }

            NormalRowSpawned?.Invoke(readOnlyRow);
            return readOnlyRow;
        }

        public bool ApplyDamage(string enemyId, int damage)
        {
            if (_outcome != null)
            {
                return false;
            }

            var killed = _formation.ApplyDamage(enemyId, damage);
            ReconcileAfterEnemyChange();
            return killed;
        }

        public void Step(double deltaTime, double playerX)
        {
            if (_outcome != null)
            {
                return;
            }

            _formation.Step(deltaTime, playerX);
            ReconcileAfterEnemyChange();
            if (_outcome != null)
            {
                return;
            }

            if (_formation.HasPlayerContact)
            {
                LatchOutcome(RunOutcome.Fail);
                return;
            }
        }

        public void BeginGateCharging()
        {
            EnsureRunActive();
            if (Phase != RightLanePhase.GateApproaching)
            {
                throw new InvalidOperationException("The gate has not approached yet.");
            }

            _gate.BeginCharging();
            Phase = RightLanePhase.GateCharging;
        }

        public bool TryAbsorbVolley(long volleyId)
        {
            return Phase == RightLanePhase.GateCharging &&
                   _gate.TryAbsorbVolley(volleyId);
        }

        public void ResolveGate(BridgeSegment playerSegment)
        {
            EnsureRunActive();
            if (Phase != RightLanePhase.GateCharging)
            {
                throw new InvalidOperationException("The gate is not charging.");
            }

            _gate.ReachCrossingLine(playerSegment);
            Phase = RightLanePhase.GateResolved;
        }

        private EnemySpawnSpec CreateNormalSpec(RunEventCard card, int row, int slot)
        {
            var contentRow = row % card.RowCount;
            var id = card.ContentId + "-" + _spawnSequence + "-r" + row +
                "-c" + contentRow + "-s" + slot;
            _spawnSequence++;
            return new EnemySpawnSpec(
                id,
                _slotLayout.Coordinates[slot],
                1d + (row * 0.08d) + (contentRow * 0.01d),
                card.Speed * 0.1d,
                card.Speed * 0.2d,
                card.HitPoints,
                card.ContentId);
        }

        private EnemySpawnSpec CreateBossSpec(RunEventCard card)
        {
            var id = card.ContentId + "-boss-" + _spawnSequence;
            _spawnSequence++;
            return new EnemySpawnSpec(
                id,
                0d,
                1.2d,
                card.Speed * 0.1d,
                card.Speed * 0.2d,
                card.HitPoints,
                card.ContentId);
        }

        private void ReconcileAfterEnemyChange()
        {
            if (_outcome != null)
            {
                return;
            }

            switch (Phase)
            {
                case RightLanePhase.BatchActive:
                    if (_formation.AliveNormalEnemyCount == 0)
                    {
                        Phase = RightLanePhase.BatchCleared;
                    }
                    break;
                case RightLanePhase.GatePending:
                    _gate.ReportAliveEnemyCount(AliveEnemyCount);
                    if (_gate.State == BuffGateState.GateApproaching)
                    {
                        Phase = RightLanePhase.GateApproaching;
                    }
                    break;
                case RightLanePhase.BossPending:
                    PromoteBossWhenClear();
                    break;
                case RightLanePhase.BossActive:
                    if (_formation.AliveBossCount == 0)
                    {
                        LatchOutcome(RunOutcome.Win);
                    }
                    break;
            }
        }

        private void PromoteBossWhenClear()
        {
            if (Phase != RightLanePhase.BossPending || AliveEnemyCount != 0)
            {
                return;
            }

            _formation.SpawnBoss(CreateBossSpec(CurrentEvent));
            Phase = RightLanePhase.BossActive;
            var boss = _formation.Enemies[_formation.Enemies.Count - 1];
            BossSpawned?.Invoke(boss);
        }

        private void LatchOutcome(RunOutcome outcome)
        {
            if (_outcome != null)
            {
                return;
            }

            _outcome = outcome;
            Phase = outcome == RunOutcome.Win
                ? RightLanePhase.Won
                : RightLanePhase.Failed;
            OutcomeLatched?.Invoke(outcome);
        }

        private void EnsureRunActive()
        {
            if (_outcome != null)
            {
                throw new InvalidOperationException("The right-lane outcome is already latched.");
            }
        }
    }
}
