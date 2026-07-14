using System;

namespace GuardBridge.Core.Combat
{
    public sealed class ProjectileState
    {
        internal ProjectileState()
        {
        }

        public long Id { get; private set; }

        public long VolleyId { get; private set; }

        public int EmitterId { get; private set; }

        public CombatBranch Branch { get; private set; }

        public int SlotIndex { get; private set; }

        public double X { get; private set; }

        public double Progress { get; private set; }

        public double PreviousProgress { get; private set; }

        public double Speed { get; private set; }

        public int Damage { get; private set; }

        public int RemainingPenetration { get; private set; }

        internal long TargetBatchVersion { get; private set; }

        internal long LastImpactedBatchVersion { get; private set; } = -1L;

        internal string LastImpactedObstacleId { get; private set; }

        public bool IsActive { get; private set; }

        internal void Activate(
            long id,
            double x,
            double progress,
            double speed,
            int damage)
        {
            Activate(
                id,
                id,
                1,
                x < 0d ? CombatBranch.Left : CombatBranch.Right,
                -1,
                x,
                progress,
                speed,
                damage,
                0,
                0L);
        }

        internal void Activate(
            long id,
            long volleyId,
            int emitterId,
            CombatBranch branch,
            int slotIndex,
            double x,
            double progress,
            double speed,
            int damage,
            int penetration,
            long targetBatchVersion)
        {
            Id = id;
            VolleyId = volleyId;
            EmitterId = emitterId;
            Branch = branch;
            SlotIndex = slotIndex;
            X = x;
            Progress = progress;
            PreviousProgress = progress;
            Speed = speed;
            Damage = damage;
            RemainingPenetration = penetration;
            TargetBatchVersion = targetBatchVersion;
            LastImpactedBatchVersion = -1L;
            LastImpactedObstacleId = null;
            IsActive = true;
        }

        internal void Advance(double deltaTime)
        {
            if (!IsActive)
            {
                return;
            }

            PreviousProgress = Progress;
            Progress += Speed * deltaTime;
        }

        internal void ConsumeImpact()
        {
            if (!IsActive)
            {
                return;
            }

            if (RemainingPenetration > 0)
            {
                RemainingPenetration--;
                return;
            }

            Deactivate();
        }

        internal void MarkBatchImpacted(long batchVersion)
        {
            LastImpactedBatchVersion = batchVersion;
        }

        internal void MarkObstacleImpacted(string obstacleId)
        {
            LastImpactedObstacleId = obstacleId;
        }

        internal void Deactivate()
        {
            IsActive = false;
        }
    }
}
