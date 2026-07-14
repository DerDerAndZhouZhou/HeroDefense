using System;
using System.Collections.Generic;
using GuardBridge.Core.Pathing;

namespace GuardBridge.Core.Combat
{
    public enum BuffGateState
    {
        EnemyActive = 0,
        GatePending = 1,
        GateApproaching = 2,
        GateCharging = 3,
        CrossingLine = 4,
        GateResolved = 5
    }

    public enum GateResolution
    {
        None = 0,
        Applied = 1,
        Missed = 2
    }

    public sealed class BuffGateController
    {
        private readonly BuffGateConfig _config;
        private readonly HashSet<long> _absorbedVolleyIds = new HashSet<long>();

        public BuffGateController(BuffGateConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            State = BuffGateState.EnemyActive;
            CurrentValue = config.InitialValue;
        }

        public BuffGateState State { get; private set; }

        public bool CanSpawnEnemies => State == BuffGateState.EnemyActive;

        public int AliveEnemyCount { get; private set; }

        public int CurrentValue { get; private set; }

        public GateResolution Resolution { get; private set; }

        public int AppliedValue { get; private set; }

        public void RequestGateEvent(int aliveEnemyCount)
        {
            if (State != BuffGateState.EnemyActive)
            {
                throw new InvalidOperationException("A gate event is already active.");
            }

            if (aliveEnemyCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(aliveEnemyCount));
            }

            AliveEnemyCount = aliveEnemyCount;
            CurrentValue = _config.InitialValue;
            Resolution = GateResolution.None;
            AppliedValue = 0;
            _absorbedVolleyIds.Clear();
            State = BuffGateState.GatePending;
            PromotePendingGateWhenClear();
        }

        public void ReportAliveEnemyCount(int aliveEnemyCount)
        {
            if (State != BuffGateState.GatePending)
            {
                throw new InvalidOperationException(
                    "Enemy counts are only accepted while a gate is pending.");
            }

            if (aliveEnemyCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(aliveEnemyCount));
            }

            AliveEnemyCount = aliveEnemyCount;
            PromotePendingGateWhenClear();
        }

        public void BeginCharging()
        {
            if (State != BuffGateState.GateApproaching)
            {
                throw new InvalidOperationException(
                    "A gate can charge only after it has approached.");
            }

            State = BuffGateState.GateCharging;
        }

        public bool TryAbsorb(ProjectileState projectile)
        {
            if (projectile == null)
            {
                throw new ArgumentNullException(nameof(projectile));
            }

            if (State != BuffGateState.GateCharging || !projectile.IsActive)
            {
                return false;
            }

            projectile.Deactivate();
            return TryAbsorbVolley(projectile.Id);
        }

        public bool TryAbsorbVolley(long volleyId)
        {
            if (State != BuffGateState.GateCharging)
            {
                return false;
            }

            if (!_absorbedVolleyIds.Add(volleyId))
            {
                return true;
            }

            CurrentValue = Math.Min(
                _config.MaximumValue,
                CurrentValue + _config.HitIncrement);
            return true;
        }

        public void ReachCrossingLine(BridgeSegment playerSegment)
        {
            if (State != BuffGateState.GateCharging)
            {
                throw new InvalidOperationException(
                    "The gate must be charging before it reaches the crossing line.");
            }

            if (playerSegment != BridgeSegment.LeftBranch &&
                playerSegment != BridgeSegment.RightBranch)
            {
                throw new ArgumentException(
                    "The player must choose the left or right branch.",
                    nameof(playerSegment));
            }

            State = BuffGateState.CrossingLine;
            if (playerSegment == BridgeSegment.RightBranch)
            {
                Resolution = GateResolution.Applied;
                AppliedValue = CurrentValue;
            }
            else
            {
                Resolution = GateResolution.Missed;
                AppliedValue = 0;
            }

            State = BuffGateState.GateResolved;
        }

        public void CompleteResolution()
        {
            if (State != BuffGateState.GateResolved)
            {
                throw new InvalidOperationException(
                    "A gate must resolve before enemy spawning can resume.");
            }

            State = BuffGateState.EnemyActive;
            AliveEnemyCount = 0;
            CurrentValue = _config.InitialValue;
            Resolution = GateResolution.None;
            AppliedValue = 0;
            _absorbedVolleyIds.Clear();
        }

        private void PromotePendingGateWhenClear()
        {
            if (State == BuffGateState.GatePending && AliveEnemyCount == 0)
            {
                State = BuffGateState.GateApproaching;
            }
        }
    }
}
