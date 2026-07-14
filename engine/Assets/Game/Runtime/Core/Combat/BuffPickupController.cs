using System;
using System.Collections.Generic;
using GuardBridge.Core.Effects;

namespace GuardBridge.Core.Combat
{
    public enum BuffPickupPhase
    {
        Opening = 0,
        Combat = 1
    }

    public enum BuffPickupStatus
    {
        Approaching = 0,
        Collected = 1,
        Missed = 2,
        Expired = 3
    }

    public sealed class BuffPickupState
    {
        internal BuffPickupState(
            string id,
            string effectId,
            int magnitude,
            BuffPickupPhase phase,
            CombatBranch branch,
            double progress,
            double speed)
        {
            Id = id;
            EffectId = effectId;
            Magnitude = magnitude;
            Phase = phase;
            Branch = branch;
            Progress = progress;
            Speed = speed;
            Status = BuffPickupStatus.Approaching;
            ConsumedTick = -1L;
        }

        public string Id { get; }
        public string EffectId { get; }
        public int Magnitude { get; }
        public BuffPickupPhase Phase { get; }
        public CombatBranch Branch { get; }
        public double Progress { get; private set; }
        public double Speed { get; }
        public BuffPickupStatus Status { get; private set; }
        public long ConsumedTick { get; private set; }

        internal void Advance(double deltaTime)
        {
            Progress = Math.Max(0d, Progress - (Speed * deltaTime));
        }

        internal void Resolve(BuffPickupStatus status, long tick)
        {
            if (Status != BuffPickupStatus.Approaching)
            {
                return;
            }

            Status = status;
            ConsumedTick = tick;
        }
    }

    public sealed class BuffPickupController
    {
        private const double ContactProgress = 0.08d;
        private readonly BuffEffectPipeline _effects;
        private readonly List<BuffPickupState> _active =
            new List<BuffPickupState>(4);

        public BuffPickupController(BuffEffectPipeline effects)
        {
            _effects = effects ?? throw new ArgumentNullException(nameof(effects));
        }

        public IReadOnlyList<BuffPickupState> ActivePickups => _active;

        public BuffPickupState LastResolved { get; private set; }

        public BuffPickupState Spawn(
            string id,
            string effectId,
            int magnitude,
            BuffPickupPhase phase,
            CombatBranch branch,
            double progress,
            double speed)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A pickup id is required.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(effectId))
            {
                throw new ArgumentException("An effect id is required.", nameof(effectId));
            }

            if (magnitude < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(magnitude));
            }

            if (branch != CombatBranch.Left && branch != CombatBranch.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(branch));
            }

            if (!IsFinite(progress) || progress <= ContactProgress || progress > 1.25d)
            {
                throw new ArgumentOutOfRangeException(nameof(progress));
            }

            if (!IsFinite(speed) || speed <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(speed));
            }

            for (var index = 0; index < _active.Count; index++)
            {
                if (string.Equals(_active[index].Id, id, StringComparison.Ordinal))
                {
                    throw new ArgumentException("Pickup ids must be unique: " + id, nameof(id));
                }
            }

            var pickup = new BuffPickupState(
                id, effectId, magnitude, phase, branch, progress, speed);
            _active.Add(pickup);
            return pickup;
        }

        public IReadOnlyList<BuffPickupState> Step(
            double deltaTime,
            CombatBranch playerBranch,
            long tick)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (playerBranch != CombatBranch.Left &&
                playerBranch != CombatBranch.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(playerBranch));
            }

            if (tick < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(tick));
            }

            var collected = new List<BuffPickupState>();
            for (var index = _active.Count - 1; index >= 0; index--)
            {
                var pickup = _active[index];
                pickup.Advance(deltaTime);
                if (pickup.Progress > ContactProgress)
                {
                    continue;
                }

                if (pickup.Branch == playerBranch)
                {
                    pickup.Resolve(BuffPickupStatus.Collected, tick);
                    _effects.Apply(pickup.EffectId, pickup.Magnitude);
                    collected.Add(pickup);
                }
                else
                {
                    pickup.Resolve(BuffPickupStatus.Missed, tick);
                }

                LastResolved = pickup;
                _active.RemoveAt(index);
            }

            collected.Reverse();
            return collected.AsReadOnly();
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
