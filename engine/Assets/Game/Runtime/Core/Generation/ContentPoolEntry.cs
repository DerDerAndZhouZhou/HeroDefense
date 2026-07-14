using System;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Generation
{
    public enum RunEventKind
    {
        RopeBuff = 0,
        EnemyEncounter = 1,
        ObstacleReward = 2,
        BuffGate = 3,
        FinaleBoss = 4,
        CombatBuffPickup = 5
    }

    public sealed class ContentPoolEntry
    {
        public ContentPoolEntry(
            string id,
            RunEventKind kind,
            double weight,
            int threatCost,
            int rewardValue,
            int durationSeconds,
            int minimumChallengeCount,
            int minimumClearCount,
            int maxPerRun)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A content id is required.", nameof(id));
            }

            if (kind < RunEventKind.RopeBuff || kind > RunEventKind.CombatBuffPickup)
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (weight <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(weight));
            }

            if (threatCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(threatCost));
            }

            if (rewardValue < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rewardValue));
            }

            if (durationSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            if (minimumChallengeCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumChallengeCount));
            }

            if (minimumClearCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minimumClearCount));
            }

            if (maxPerRun <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPerRun));
            }

            Id = id;
            Kind = kind;
            Weight = weight;
            ThreatCost = threatCost;
            RewardValue = rewardValue;
            DurationSeconds = durationSeconds;
            MinimumChallengeCount = minimumChallengeCount;
            MinimumClearCount = minimumClearCount;
            MaxPerRun = maxPerRun;
        }

        public string Id { get; }

        public RunEventKind Kind { get; }

        public double Weight { get; }

        public int ThreatCost { get; }

        public int RewardValue { get; }

        public int DurationSeconds { get; }

        public int MinimumChallengeCount { get; }

        public int MinimumClearCount { get; }

        public int MaxPerRun { get; }

        public bool IsUnlocked(PlayerProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            return progress.ChallengeCount >= MinimumChallengeCount &&
                   progress.ClearCount >= MinimumClearCount;
        }
    }
}
