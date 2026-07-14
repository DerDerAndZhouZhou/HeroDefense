using System;

namespace GuardBridge.Core.Combat
{
    public sealed class RewardPickupState
    {
        private readonly double _travelDuration;

        internal RewardPickupState(
            long id,
            string rewardId,
            string rewardEffectId,
            int rewardMagnitude,
            string sourceObstacleId,
            double sourcePosition,
            double travelDuration)
        {
            if (travelDuration <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(travelDuration));
            }

            Id = id;
            RewardId = rewardId ?? throw new ArgumentNullException(nameof(rewardId));
            RewardEffectId = rewardEffectId;
            if (rewardMagnitude < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rewardMagnitude));
            }

            RewardMagnitude = rewardMagnitude;
            SourceObstacleId = sourceObstacleId ??
                throw new ArgumentNullException(nameof(sourceObstacleId));
            if (!IsFinite(sourcePosition))
            {
                throw new ArgumentOutOfRangeException(nameof(sourcePosition));
            }

            SourcePosition = sourcePosition;
            _travelDuration = travelDuration;
        }

        public long Id { get; }

        public string RewardId { get; }

        public string RewardEffectId { get; }

        public int RewardMagnitude { get; }

        public string SourceObstacleId { get; }

        public double SourcePosition { get; }

        public double DestinationX { get; private set; }

        public double Progress { get; private set; }

        public bool IsArrived => Progress >= 1d;

        internal void Step(double deltaTime)
        {
            Step(deltaTime, DestinationX);
        }

        internal void Step(double deltaTime, double destinationX)
        {
            if (!IsFinite(destinationX))
            {
                throw new ArgumentOutOfRangeException(nameof(destinationX));
            }

            DestinationX = destinationX;
            if (IsArrived)
            {
                return;
            }

            Progress = Math.Min(1d, Progress + (deltaTime / _travelDuration));
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
