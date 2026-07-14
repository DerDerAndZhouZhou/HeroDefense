using System;
using System.Collections.Generic;
using GuardBridge.Core.Approach;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Pathing;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Session
{
    public sealed class RunSession
    {
        public const double FixedStepSeconds = 1d / 60d;
        public const int DefaultMaximumCatchUpSteps = 8;

        private const double ScheduleEpsilon = 0.000000001d;
        private const double LandingDurationSeconds = 0.7d;
        private const double ProjectileSpeed = 1.6d;

        private readonly string _sessionId;
        private readonly RunRecipe _recipe;
        private readonly RunContext _context;
        private readonly BuffEffectPipeline _effects;
        private readonly LeftLaneController _leftLane;
        private readonly RightLaneDirector _rightLane;
        private readonly LaneAttackSystem _attacks;
        private readonly ProjectileSimulationSystem _projectiles;
        private readonly BuffPickupController _combatBuffs;
        private readonly RunProgressService _progress;
        private readonly int _maximumCatchUpSteps;
        private readonly OpeningApproachController _opening;
        private readonly GameFlowController _flow = new GameFlowController();
        private readonly List<RunEventCard> _schedule = new List<RunEventCard>();
        private readonly List<RunSessionEvent> _events = new List<RunSessionEvent>();

        private double _presentedTime;
        private long _processedTickCount;
        private double _elapsedTime;
        private double _scheduledTime;
        private double _landingElapsed;
        private double _activeEventElapsed;
        private double _timeUntilNextVolley;
        private int _scheduleIndex = -1;
        private int _spawnedRowsForActiveEvent;
        private long _snapshotSequence;
        private long _eventSequence;
        private CombatBranch _selectedBranch = CombatBranch.Left;
        private RunEventCard _activeEvent;
        private RunOutcome? _result;
        private EnemyState _boss;
        private bool _begun;
        private bool _outcomePersisted;

        public RunSession(
            string sessionId,
            RunRecipe recipe,
            RunContext context,
            BuffEffectPipeline effects,
            LeftLaneController leftLane,
            RightLaneDirector rightLane,
            LaneAttackSystem attacks,
            ProjectileSimulationSystem projectiles,
            RunProgressService progress,
            int maximumCatchUpSteps = DefaultMaximumCatchUpSteps)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                throw new ArgumentException("A session id is required.", nameof(sessionId));
            }

            if (maximumCatchUpSteps <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumCatchUpSteps));
            }

            _sessionId = sessionId;
            _recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _effects = effects ?? throw new ArgumentNullException(nameof(effects));
            _leftLane = leftLane ?? throw new ArgumentNullException(nameof(leftLane));
            _rightLane = rightLane ?? throw new ArgumentNullException(nameof(rightLane));
            _attacks = attacks ?? throw new ArgumentNullException(nameof(attacks));
            _projectiles = projectiles ??
                throw new ArgumentNullException(nameof(projectiles));
            _combatBuffs = new BuffPickupController(_effects);
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            _maximumCatchUpSteps = maximumCatchUpSteps;
            _opening = new OpeningApproachController(
                recipe.RopeChoices,
                new OpeningApproachConfig(10d, new[] { 0.25d, 0.50d, 0.75d }),
                ApproachLane.Left);

            for (var index = 0; index < recipe.BridgeEvents.Count; index++)
            {
                _schedule.Add(recipe.BridgeEvents[index]);
            }

            _schedule.Add(recipe.Finale);
            _flow.PhaseChanged += HandlePhaseChanged;
            _leftLane.RewardSpawned += HandleRewardSpawned;
            _leftLane.RewardArrived += HandleRewardArrived;
            _rightLane.NormalRowSpawned += HandleNormalRowSpawned;
            _rightLane.GateRequested += HandleGateRequested;
            _rightLane.BossSpawned += HandleBossSpawned;
            _rightLane.OutcomeLatched += HandleOutcomeLatched;
            RebuildSnapshot();
        }

        public RunSessionSnapshot Snapshot { get; private set; }

        public GameFlowPhase Phase => _flow.Phase;

        public void Begin()
        {
            if (_begun)
            {
                return;
            }

            _begun = true;
            _progress.Begin(_sessionId);
            _opening.Begin(new PlayerProgress());
            _flow.TryTransition(GameFlowPhase.Opening);
            PublishSnapshot();
        }

        public void SelectBranch(CombatBranch branch)
        {
            ValidateBranch(branch);
            if (_flow.IsTerminal)
            {
                return;
            }

            _selectedBranch = branch;
            if (_flow.Phase == GameFlowPhase.Opening)
            {
                _opening.SelectLane(branch == CombatBranch.Left
                    ? ApproachLane.Left
                    : ApproachLane.Right);
            }

            PublishSnapshot();
        }

        public void Advance(double deltaTime)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            _presentedTime += deltaTime;
            if (!IsFinite(_presentedTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            var eligibleTickCount = (long)Math.Floor(
                _presentedTime / FixedStepSeconds);
            var availableTicks = eligibleTickCount - _processedTickCount;
            var steps = (int)Math.Min(
                Math.Max(0L, availableTicks),
                _maximumCatchUpSteps);
            for (var index = 0; index < steps; index++)
            {
                _processedTickCount++;
                FixedStep();
            }

            RebuildSnapshot();
        }

        public bool FireVolley(int emitterId = 1)
        {
            if ((_flow.Phase != GameFlowPhase.Combat &&
                 _flow.Phase != GameFlowPhase.Boss) ||
                _flow.IsTerminal)
            {
                return false;
            }

            EmitVolley(emitterId);
            PublishSnapshot();
            return true;
        }

        public ObstacleHitResult ApplyLeftVolleyDamage(int damage)
        {
            if ((_flow.Phase != GameFlowPhase.Combat &&
                 _flow.Phase != GameFlowPhase.Boss) ||
                _flow.IsTerminal)
            {
                return ObstacleHitResult.Ignored;
            }

            var result = _leftLane.ApplyVolleyDamage(damage);
            _leftLane.Step(0d, GetPlayerX());
            PublishSnapshot();
            return result;
        }

        public IReadOnlyList<RunSessionEvent> DrainEvents()
        {
            if (_events.Count == 0)
            {
                return Array.Empty<RunSessionEvent>();
            }

            var drained = new List<RunSessionEvent>(_events).AsReadOnly();
            _events.Clear();
            return drained;
        }

        private void FixedStep()
        {
            if (!_begun || _flow.IsTerminal)
            {
                return;
            }

            _elapsedTime += FixedStepSeconds;
            switch (_flow.Phase)
            {
                case GameFlowPhase.Opening:
                    StepOpening();
                    break;
                case GameFlowPhase.Landing:
                    StepLanding();
                    break;
                case GameFlowPhase.Combat:
                case GameFlowPhase.Boss:
                    StepRun();
                    break;
            }

            PublishSnapshot();
        }

        private void StepOpening()
        {
            _scheduledTime += FixedStepSeconds;
            var collected = _opening.Step(FixedStepSeconds);
            for (var index = 0; index < collected.Count; index++)
            {
                _effects.Apply(collected[index], 1);
            }

            if (_opening.CanEnterBridge)
            {
                _flow.TryTransition(GameFlowPhase.Landing);
                _landingElapsed = 0d;
            }
        }

        private void StepLanding()
        {
            _landingElapsed += FixedStepSeconds;
            if (_landingElapsed + ScheduleEpsilon < LandingDurationSeconds)
            {
                return;
            }

            _flow.TryTransition(GameFlowPhase.Combat);
            var leftObstacles = _leftLane.Snapshot.Obstacles;
            for (var index = 0; index < leftObstacles.Count; index++)
            {
                _leftLane.ActivateObstacle(leftObstacles[index].Id);
            }
            _timeUntilNextVolley = 0d;
            StartNextEventIfDue();
        }

        private void StepRun()
        {
            StepProjectiles();
            if (_flow.IsTerminal)
            {
                return;
            }

            var playerX = GetPlayerX();
            _leftLane.Step(FixedStepSeconds, playerX);
            _rightLane.Step(FixedStepSeconds, playerX);
            if (_flow.IsTerminal)
            {
                return;
            }

            _scheduledTime += FixedStepSeconds;
            StartNextEventIfDue();
            StepActiveEvent();
            QueueAutomaticVolleys();
        }

        private void StartNextEventIfDue()
        {
            if (_activeEvent != null || _flow.IsTerminal)
            {
                return;
            }

            var nextIndex = _scheduleIndex + 1;
            if (nextIndex >= _schedule.Count)
            {
                return;
            }

            var next = _schedule[nextIndex];
            if (_scheduledTime + ScheduleEpsilon < next.ScheduledStartSeconds)
            {
                return;
            }

            _scheduleIndex = nextIndex;
            _activeEvent = next;
            _activeEventElapsed = 0d;
            _spawnedRowsForActiveEvent = 0;

            switch (next.Kind)
            {
                case RunEventKind.EnemyEncounter:
                    _projectiles.BeginActiveEnemyBatch();
                    _rightLane.RequestNextEvent();
                    break;
                case RunEventKind.BuffGate:
                    _projectiles.ClearActiveEnemyBatch();
                    _rightLane.RequestNextEvent();
                    if (next.Kind == RunEventKind.BuffGate &&
                        _rightLane.Phase == RightLanePhase.GateApproaching)
                    {
                        _rightLane.BeginGateCharging();
                    }
                    break;
                case RunEventKind.ObstacleReward:
                    _leftLane.ActivateObstacle(
                        ObstacleDefinition.BuildRecipeObstacleId(next));
                    break;
                case RunEventKind.CombatBuffPickup:
                    _projectiles.ClearActiveEnemyBatch();
                    SpawnCombatBuffPickup(next);
                    break;
                case RunEventKind.FinaleBoss:
                    _projectiles.ClearActiveEnemyBatch();
                    _flow.TryTransition(GameFlowPhase.Boss);
                    _rightLane.RequestNextEvent();
                    break;
                default:
                    throw new InvalidOperationException(
                        "Unsupported scheduled run event: " + next.Kind);
            }
        }

        private void StepActiveEvent()
        {
            if (_activeEvent == null || _flow.IsTerminal)
            {
                return;
            }

            _activeEventElapsed += FixedStepSeconds;
            switch (_activeEvent.Kind)
            {
                case RunEventKind.EnemyEncounter:
                    SpawnRowsDue();
                    if (_spawnedRowsForActiveEvent == RightLaneDirector.RowsPerBatch &&
                        _rightLane.Phase == RightLanePhase.BatchCleared)
                    {
                        CompleteActiveEvent();
                    }
                    break;
                case RunEventKind.ObstacleReward:
                    if (_activeEventElapsed + ScheduleEpsilon >= _activeEvent.DurationSeconds)
                    {
                        CompleteActiveEvent();
                    }
                    break;
                case RunEventKind.BuffGate:
                    if (_activeEventElapsed + ScheduleEpsilon >= _activeEvent.DurationSeconds)
                    {
                        ResolveGate();
                    }
                    break;
                case RunEventKind.CombatBuffPickup:
                    StepCombatBuffPickup();
                    break;
            }
        }

        private void SpawnCombatBuffPickup(RunEventCard card)
        {
            var travelDuration = Math.Max(
                FixedStepSeconds,
                card.DurationSeconds);
            _combatBuffs.Spawn(
                card.ContentId + "-" + _scheduleIndex,
                card.RewardOrEffectId,
                Math.Max(1, card.RewardValue),
                BuffPickupPhase.Combat,
                CombatBranch.Right,
                1d,
                (1d - 0.08d) / travelDuration);
            QueueEvent(
                RunSessionEventKind.BuffPickupAppeared,
                card.ContentId,
                CombatBranch.Right,
                null,
                null,
                card.RewardValue);
        }

        private void StepCombatBuffPickup()
        {
            var collected = _combatBuffs.Step(
                FixedStepSeconds,
                _selectedBranch,
                _processedTickCount);
            for (var index = 0; index < collected.Count; index++)
            {
                QueueEvent(
                    RunSessionEventKind.BuffPickupCollected,
                    collected[index].EffectId,
                    collected[index].Branch,
                    null,
                    null,
                    collected[index].Magnitude);
            }

            if (_combatBuffs.ActivePickups.Count == 0)
            {
                if (collected.Count == 0 && _combatBuffs.LastResolved != null)
                {
                    QueueEvent(
                        RunSessionEventKind.BuffPickupMissed,
                        _combatBuffs.LastResolved.EffectId,
                        _combatBuffs.LastResolved.Branch,
                        null,
                        null,
                        0);
                }

                CompleteActiveEvent();
            }
        }

        private void SpawnRowsDue()
        {
            while (_spawnedRowsForActiveEvent < RightLaneDirector.RowsPerBatch &&
                   _rightLane.CanSpawnRows)
            {
                _rightLane.SpawnNextRow();
                _spawnedRowsForActiveEvent++;
            }
        }

        private void ResolveGate()
        {
            if (_rightLane.Phase != RightLanePhase.GateCharging)
            {
                return;
            }

            var applied = _selectedBranch == CombatBranch.Right;
            var magnitude = applied ? _rightLane.Snapshot.GateValue : 0;
            _rightLane.ResolveGate(applied
                ? BridgeSegment.RightBranch
                : BridgeSegment.LeftBranch);
            if (applied)
            {
                _effects.Apply(_activeEvent.RewardOrEffectId, magnitude);
                QueueEvent(
                    RunSessionEventKind.GateApplied,
                    _activeEvent.ContentId,
                    _selectedBranch,
                    null,
                    null,
                    magnitude);
            }

            CompleteActiveEvent();
        }

        private void CompleteActiveEvent()
        {
            if (_activeEvent != null &&
                _activeEvent.Kind == RunEventKind.EnemyEncounter)
            {
                _projectiles.ClearActiveEnemyBatch();
            }

            _activeEvent = null;
            _activeEventElapsed = 0d;
            StartNextEventIfDue();
        }

        private void QueueAutomaticVolleys()
        {
            _timeUntilNextVolley -= FixedStepSeconds;
            while (_timeUntilNextVolley <= ScheduleEpsilon)
            {
                for (var emitterId = 1;
                     emitterId <= _context.PeopleCount;
                     emitterId++)
                {
                    EmitVolley(emitterId);
                }

                var perEmitterFireRate =
                    _context.BaseFireRate * _context.FireRateMultiplier;
                _timeUntilNextVolley += 1d / perEmitterFireRate;
            }
        }

        private VolleyIntent EmitVolley(int emitterId)
        {
            var intent = _attacks.Emit(_scheduledTime, _selectedBranch, emitterId);
            var spawned = _projectiles.SpawnVolley(
                intent.Id,
                emitterId,
                intent.Branch,
                ProjectileSpeed,
                intent.Damage,
                intent.Penetration);
            QueueEvent(
                RunSessionEventKind.VolleyRequested,
                _activeEvent == null ? null : _activeEvent.ContentId,
                intent.Branch,
                intent,
                null,
                0);
            for (var index = 0; index < spawned.Count; index++)
            {
                QueueEvent(
                    RunSessionEventKind.ProjectileSpawned,
                    spawned[index].Id.ToString(),
                    intent.Branch,
                    intent,
                    null,
                    spawned[index].Damage);
            }

            return intent;
        }

        private void StepProjectiles()
        {
            var result = _projectiles.StepFixed();
            for (var index = 0; index < result.Impacts.Count; index++)
            {
                var impact = result.Impacts[index];
                QueueEvent(
                    RunSessionEventKind.ProjectileImpacted,
                    impact.TargetId,
                    null,
                    null,
                    null,
                    impact.Damage,
                    impact);
            }
        }

        private void HandlePhaseChanged(GameFlowPhase next)
        {
            QueueEvent(
                RunSessionEventKind.PhaseChanged,
                _activeEvent == null ? null : _activeEvent.ContentId,
                null,
                null,
                null,
                0);
        }

        private void HandleRewardSpawned(LeftLaneRewardEvent reward)
        {
            QueueEvent(
                RunSessionEventKind.RewardPickup,
                reward.RewardId,
                CombatBranch.Left,
                null,
                null,
                reward.RewardMagnitude);
        }

        private void HandleRewardArrived(LeftLaneRewardEvent reward)
        {
            QueueEvent(
                RunSessionEventKind.RewardApplied,
                reward.RewardId,
                CombatBranch.Left,
                null,
                null,
                reward.RewardMagnitude);
        }

        private void HandleNormalRowSpawned(IReadOnlyList<EnemyState> row)
        {
            var ids = new List<string>(row.Count);
            for (var index = 0; index < row.Count; index++)
            {
                ids.Add(row[index].Id);
            }

            _projectiles.AddActiveEnemyRow(ids);
            QueueEvent(
                RunSessionEventKind.NormalRowSpawnRequested,
                _activeEvent == null ? null : _activeEvent.ContentId,
                CombatBranch.Right,
                null,
                null,
                row.Count);
        }

        private void HandleGateRequested()
        {
            QueueEvent(
                RunSessionEventKind.GateAppeared,
                _activeEvent == null ? null : _activeEvent.ContentId,
                CombatBranch.Right,
                null,
                null,
                0);
        }

        private void HandleBossSpawned(EnemyState boss)
        {
            _boss = boss;
            _projectiles.SetActiveBoss(boss.Id);
            QueueEvent(
                RunSessionEventKind.BossAppeared,
                boss.Spec.ArchetypeId,
                CombatBranch.Right,
                null,
                null,
                boss.MaximumHealth);
        }

        private void HandleOutcomeLatched(RunOutcome outcome)
        {
            if (_outcomePersisted)
            {
                return;
            }

            _outcomePersisted = true;
            _result = outcome;
            if (outcome == RunOutcome.Win)
            {
                QueueEvent(
                    RunSessionEventKind.BossDied,
                    _recipe.Finale.ContentId,
                    CombatBranch.Right,
                    null,
                    null,
                    0);
                _flow.TryTransition(GameFlowPhase.ResultWin);
                _progress.Complete(_sessionId);
                QueueEvent(RunSessionEventKind.RunWon, null, null, null, null, 0);
            }
            else
            {
                _flow.TryTransition(GameFlowPhase.ResultFail);
                _progress.Fail(_sessionId);
                QueueEvent(RunSessionEventKind.RunFailed, null, null, null, null, 0);
            }
        }

        private void QueueEvent(
            RunSessionEventKind kind,
            string contentId,
            CombatBranch? branch,
            VolleyIntent? volley,
            BranchAttackResult? result,
            int magnitude,
            ProjectileImpact? projectileImpact = null)
        {
            _eventSequence++;
            _events.Add(new RunSessionEvent(
                _eventSequence,
                kind,
                _flow.Phase,
                contentId,
                branch,
                volley,
                result,
                magnitude,
                projectileImpact));
        }

        private void PublishSnapshot()
        {
            _snapshotSequence++;
            RebuildSnapshot();
        }

        private void RebuildSnapshot()
        {
            var right = _rightLane.Snapshot;
            var enemies = new List<RunEnemySnapshot>();
            var rows = new List<RunEnemyRowSnapshot>();
            for (var rowIndex = 0; rowIndex < _rightLane.SpawnedRows.Count; rowIndex++)
            {
                var row = _rightLane.SpawnedRows[rowIndex];
                var rowEnemies = new List<RunEnemySnapshot>(row.Count);
                for (var enemyIndex = 0; enemyIndex < row.Count; enemyIndex++)
                {
                    var copied = new RunEnemySnapshot(row[enemyIndex]);
                    rowEnemies.Add(copied);
                    enemies.Add(copied);
                }

                rows.Add(new RunEnemyRowSnapshot(rowIndex, rowEnemies));
            }

            RunEnemySnapshot boss = null;
            if (_boss != null)
            {
                boss = new RunEnemySnapshot(_boss);
                enemies.Add(boss);
            }
            var gateActive = right.Phase == RightLanePhase.GatePending ||
                right.Phase == RightLanePhase.GateApproaching ||
                right.Phase == RightLanePhase.GateCharging ||
                right.Phase == RightLanePhase.GateResolved;
            var projectiles = new List<RunProjectileSnapshot>();
            for (var index = 0; index < _projectiles.Projectiles.Count; index++)
            {
                var projectile = _projectiles.Projectiles[index];
                if (projectile.IsActive)
                {
                    projectiles.Add(new RunProjectileSnapshot(projectile));
                }
            }

            var combatBuffPickups = new List<RunBuffPickupSnapshot>();
            for (var index = 0;
                 index < _combatBuffs.ActivePickups.Count;
                 index++)
            {
                combatBuffPickups.Add(new RunBuffPickupSnapshot(
                    _combatBuffs.ActivePickups[index]));
            }

            Snapshot = new RunSessionSnapshot(
                _snapshotSequence,
                _eventSequence,
                _flow.Phase,
                _elapsedTime,
                _scheduledTime,
                GetPendingTime(),
                _opening.Progress,
                _opening.CollectedBuffIds,
                _context.Attack,
                _context.PeopleCount,
                _context.FireRate,
                _context.Penetration,
                _selectedBranch,
                _selectedBranch,
                _activeEvent,
                _leftLane.Snapshot,
                right,
                rows,
                enemies,
                projectiles,
                combatBuffPickups,
                boss,
                gateActive,
                right.Phase == RightLanePhase.BossActive,
                _result);
        }

        private double GetPendingTime()
        {
            var pending = _presentedTime -
                (_processedTickCount * FixedStepSeconds);
            return pending < 0d ? 0d : pending;
        }

        private double GetPlayerX()
        {
            return _selectedBranch == CombatBranch.Left
                ? BranchSlotLayout.LeftBranchCenter
                : BranchSlotLayout.RightBranchCenter;
        }

        private static void ValidateBranch(CombatBranch branch)
        {
            if (branch != CombatBranch.Left && branch != CombatBranch.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(branch));
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
