using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Combat
{
    public enum ObstacleHitResult
    {
        Ignored = 0,
        Damaged = 1,
        Destroyed = 2
    }

    public sealed class ObstacleQueueController
    {
        private readonly List<ObstacleState> _obstacles = new List<ObstacleState>();
        private readonly List<RewardPickupState> _activeRewards =
            new List<RewardPickupState>();
        private readonly double _rewardTravelDuration;
        private int _frontIndex;
        private long _nextRewardId = 1;

        public ObstacleQueueController(
            IEnumerable<ObstacleDefinition> definitions,
            double rewardTravelDuration)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException(nameof(definitions));
            }

            if (rewardTravelDuration <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(rewardTravelDuration));
            }

            _rewardTravelDuration = rewardTravelDuration;
            foreach (var definition in definitions)
            {
                if (definition == null)
                {
                    throw new ArgumentException(
                        "Obstacle definitions cannot contain null.",
                        nameof(definitions));
                }

                var status = _obstacles.Count == 0 && !definition.RequiresActivation
                    ? ObstacleStatus.Attackable
                    : ObstacleStatus.Waiting;
                _obstacles.Add(new ObstacleState(definition, status));
            }
        }

        public IReadOnlyList<ObstacleState> Obstacles => _obstacles;

        public IReadOnlyList<RewardPickupState> ActiveRewards => _activeRewards;

        public ObstacleState Front =>
            _frontIndex < _obstacles.Count ? _obstacles[_frontIndex] : null;

        public bool IsComplete => Front == null;

        public ObstacleHitResult ApplyDamage(int damage)
        {
            return ApplyDamage(damage, 0d);
        }

        public ObstacleHitResult ApplyDamage(int damage, double sourcePosition)
        {
            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            if (!IsFinite(sourcePosition))
            {
                throw new ArgumentOutOfRangeException(nameof(sourcePosition));
            }

            var front = Front;
            if (front == null || front.Status != ObstacleStatus.Attackable)
            {
                return ObstacleHitResult.Ignored;
            }

            if (!front.ApplyDamage(damage))
            {
                return ObstacleHitResult.Damaged;
            }

            _activeRewards.Add(new RewardPickupState(
                _nextRewardId++,
                front.RewardId,
                front.RewardEffectId,
                front.RewardMagnitude,
                front.Id,
                sourcePosition,
                _rewardTravelDuration));
            _frontIndex++;
            if (Front != null && Front.IsActivated)
            {
                Front.SetStatus(ObstacleStatus.Repositioning);
            }

            return ObstacleHitResult.Destroyed;
        }

        public bool Activate(string obstacleId)
        {
            if (string.IsNullOrWhiteSpace(obstacleId))
            {
                throw new ArgumentException(
                    "An obstacle id is required.", nameof(obstacleId));
            }

            for (var index = 0; index < _obstacles.Count; index++)
            {
                var obstacle = _obstacles[index];
                if (!string.Equals(obstacle.Id, obstacleId, StringComparison.Ordinal) ||
                    obstacle.IsActivated)
                {
                    continue;
                }

                obstacle.Activate();
                if (ReferenceEquals(obstacle, Front))
                {
                    obstacle.SetStatus(_frontIndex == 0
                        ? ObstacleStatus.Attackable
                        : ObstacleStatus.Repositioning);
                }

                return true;
            }

            return false;
        }

        public void CompleteRepositioning()
        {
            var front = Front;
            if (front == null || front.Status != ObstacleStatus.Repositioning)
            {
                throw new InvalidOperationException(
                    "Only the repositioning front obstacle can become attackable.");
            }

            front.SetStatus(ObstacleStatus.Attackable);
        }

        public void StepRewards(double deltaTime)
        {
            StepRewards(deltaTime, null);
        }

        public void StepRewards(double deltaTime, double playerX)
        {
            if (!IsFinite(playerX))
            {
                throw new ArgumentOutOfRangeException(nameof(playerX));
            }

            StepRewards(deltaTime, (double?)playerX);
        }

        private void StepRewards(double deltaTime, double? playerX)
        {
            if (deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            for (var index = 0; index < _activeRewards.Count; index++)
            {
                var reward = _activeRewards[index];
                if (playerX.HasValue)
                {
                    reward.Step(deltaTime, playerX.Value);
                }
                else
                {
                    reward.Step(deltaTime);
                }
            }
        }

        public IReadOnlyList<string> CollectArrivedRewards()
        {
            var collected = new List<string>();
            var states = CollectArrivedRewardStates();
            for (var index = 0; index < states.Count; index++)
            {
                collected.Add(states[index].RewardId);
            }

            return collected;
        }

        public IReadOnlyList<RewardPickupState> CollectArrivedRewardStates()
        {
            var collected = new List<RewardPickupState>();
            for (var index = 0; index < _activeRewards.Count;)
            {
                var reward = _activeRewards[index];
                if (!reward.IsArrived)
                {
                    index++;
                    continue;
                }

                collected.Add(reward);
                _activeRewards.RemoveAt(index);
            }

            return collected;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
