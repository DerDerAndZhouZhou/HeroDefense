using System;
using System.Collections.Generic;
using GuardBridge.Core.Effects;

namespace GuardBridge.Core.Combat
{
    public readonly struct LeftLaneRewardEvent
    {
        internal LeftLaneRewardEvent(RewardPickupState reward)
        {
            Id = reward.Id;
            RewardId = reward.RewardId;
            RewardEffectId = reward.RewardEffectId;
            RewardMagnitude = reward.RewardMagnitude;
            SourceObstacleId = reward.SourceObstacleId;
            SourcePosition = reward.SourcePosition;
            Progress = reward.Progress;
            DestinationX = reward.DestinationX;
        }

        public long Id { get; }

        public string RewardId { get; }

        public string RewardEffectId { get; }

        public int RewardMagnitude { get; }

        public string SourceObstacleId { get; }

        public double SourcePosition { get; }

        public double Progress { get; }

        public double DestinationX { get; }
    }

    public readonly struct LeftLaneObstacleSnapshot
    {
        internal LeftLaneObstacleSnapshot(
            ObstacleState state,
            double queuePosition)
        {
            Id = state.Id;
            CurrentHealth = state.CurrentHealth;
            MaximumHealth = state.MaximumHealth;
            RewardId = state.RewardId;
            RewardEffectId = state.RewardEffectId;
            RewardMagnitude = state.RewardMagnitude;
            Status = state.Status;
            QueuePosition = queuePosition;
        }

        public string Id { get; }

        public int CurrentHealth { get; }

        public int MaximumHealth { get; }

        public string RewardId { get; }

        public string RewardEffectId { get; }

        public int RewardMagnitude { get; }

        public ObstacleStatus Status { get; }

        public double QueuePosition { get; }
    }

    public sealed class LeftLaneSnapshot
    {
        internal LeftLaneSnapshot(
            IReadOnlyList<LeftLaneObstacleSnapshot> obstacles,
            IReadOnlyList<LeftLaneRewardEvent> rewards,
            double playerX)
        {
            Obstacles = obstacles;
            Rewards = rewards;
            PlayerX = playerX;
        }

        public IReadOnlyList<LeftLaneObstacleSnapshot> Obstacles { get; }

        public IReadOnlyList<LeftLaneRewardEvent> Rewards { get; }

        public double PlayerX { get; }
    }

    public sealed class LeftLaneController
    {
        private readonly ObstacleQueueController _queue;
        private readonly BuffEffectPipeline _effects;
        private readonly double _repositionDuration;
        private readonly string _rewardEffectId;
        private readonly int _rewardMagnitude;
        private readonly HashSet<long> _knownRewardIds = new HashSet<long>();
        private readonly List<LeftLaneRewardEvent> _arrivedRewardEndpoints =
            new List<LeftLaneRewardEvent>(4);
        private string _repositioningObstacleId;
        private double _repositionElapsed;
        private double _playerX;

        public LeftLaneController(
            ObstacleQueueController queue,
            BuffEffectPipeline effects,
            double repositionDuration,
            string rewardEffectId,
            int rewardMagnitude)
        {
            _queue = queue ?? throw new ArgumentNullException(nameof(queue));
            _effects = effects ?? throw new ArgumentNullException(nameof(effects));
            if (!IsFinite(repositionDuration) || repositionDuration <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(repositionDuration));
            }

            if (string.IsNullOrWhiteSpace(rewardEffectId))
            {
                throw new ArgumentException(
                    "A reward effect id is required.",
                    nameof(rewardEffectId));
            }

            if (rewardMagnitude < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rewardMagnitude));
            }

            _repositionDuration = repositionDuration;
            _rewardEffectId = rewardEffectId;
            _rewardMagnitude = rewardMagnitude;
            Snapshot = BuildSnapshot();
        }

        public event Action<LeftLaneRewardEvent> RewardSpawned;

        public event Action<LeftLaneRewardEvent> RewardArrived;

        public event Action<string> ObstacleRepositionStarted;

        public event Action<string> ObstacleRepositionCompleted;

        public LeftLaneSnapshot Snapshot { get; private set; }

        public ObstacleHitResult ApplyVolleyDamage(int damage)
        {
            var result = _queue.ApplyDamage(damage, 0d);
            _queue.StepRewards(0d, _playerX);
            DetectNewTransitions();
            Snapshot = BuildSnapshot();
            return result;
        }

        public bool ActivateObstacle(string obstacleId)
        {
            var activated = _queue.Activate(obstacleId);
            DetectNewTransitions();
            Snapshot = BuildSnapshot();
            return activated;
        }

        public void Step(double deltaTime, double playerX)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (!IsFinite(playerX))
            {
                throw new ArgumentOutOfRangeException(nameof(playerX));
            }

            _playerX = playerX;
            if (deltaTime > 0d)
            {
                _arrivedRewardEndpoints.Clear();
            }

            _queue.StepRewards(0d, playerX);
            DetectNewTransitions();
            _queue.StepRewards(deltaTime, playerX);
            StepRepositioning(deltaTime);

            var arrived = _queue.CollectArrivedRewardStates();
            for (var index = 0; index < arrived.Count; index++)
            {
                var reward = arrived[index];
                var endpoint = new LeftLaneRewardEvent(reward);
                _effects.Apply(
                    reward.RewardEffectId ?? _rewardEffectId,
                    reward.RewardEffectId == null
                        ? _rewardMagnitude
                        : reward.RewardMagnitude);
                _knownRewardIds.Remove(reward.Id);
                _arrivedRewardEndpoints.Add(endpoint);
                RewardArrived?.Invoke(endpoint);
            }

            Snapshot = BuildSnapshot();
        }

        private void DetectNewTransitions()
        {
            var rewards = _queue.ActiveRewards;
            for (var index = 0; index < rewards.Count; index++)
            {
                var reward = rewards[index];
                if (_knownRewardIds.Add(reward.Id))
                {
                    RewardSpawned?.Invoke(new LeftLaneRewardEvent(reward));
                }
            }

            var front = _queue.Front;
            if (front == null ||
                front.Status != ObstacleStatus.Repositioning ||
                string.Equals(
                    _repositioningObstacleId,
                    front.Id,
                    StringComparison.Ordinal))
            {
                return;
            }

            _repositioningObstacleId = front.Id;
            _repositionElapsed = 0d;
            ObstacleRepositionStarted?.Invoke(front.Id);
        }

        private void StepRepositioning(double deltaTime)
        {
            if (_repositioningObstacleId == null)
            {
                return;
            }

            _repositionElapsed = Math.Min(
                _repositionDuration,
                _repositionElapsed + deltaTime);
            if (_repositionElapsed < _repositionDuration)
            {
                return;
            }

            var completedId = _repositioningObstacleId;
            _queue.CompleteRepositioning();
            _repositioningObstacleId = null;
            _repositionElapsed = 0d;
            ObstacleRepositionCompleted?.Invoke(completedId);
        }

        private LeftLaneSnapshot BuildSnapshot()
        {
            var obstacles = new List<LeftLaneObstacleSnapshot>(
                _queue.Obstacles.Count);
            var repositionOffset = _repositioningObstacleId == null
                ? 0d
                : 1d - Math.Min(1d, _repositionElapsed / _repositionDuration);
            var visibleIndex = 0;
            for (var index = 0; index < _queue.Obstacles.Count; index++)
            {
                var obstacle = _queue.Obstacles[index];
                var position = obstacle.Status == ObstacleStatus.Destroyed
                    ? 0d
                    : visibleIndex + repositionOffset;
                obstacles.Add(new LeftLaneObstacleSnapshot(obstacle, position));
                if (obstacle.Status != ObstacleStatus.Destroyed)
                {
                    visibleIndex++;
                }
            }

            var rewards = new List<LeftLaneRewardEvent>(
                _queue.ActiveRewards.Count);
            for (var index = 0; index < _queue.ActiveRewards.Count; index++)
            {
                rewards.Add(new LeftLaneRewardEvent(_queue.ActiveRewards[index]));
            }

            for (var index = 0; index < _arrivedRewardEndpoints.Count; index++)
            {
                rewards.Add(_arrivedRewardEndpoints[index]);
            }

            return new LeftLaneSnapshot(
                obstacles.AsReadOnly(),
                rewards.AsReadOnly(),
                _playerX);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
