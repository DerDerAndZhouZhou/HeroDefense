using System;

namespace GuardBridge.Core.Combat
{
    public enum ObstacleStatus
    {
        Waiting = 0,
        Attackable = 1,
        Repositioning = 2,
        Destroyed = 3
    }

    public sealed class ObstacleState
    {
        internal ObstacleState(ObstacleDefinition definition, ObstacleStatus status)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            CurrentHealth = definition.MaximumHealth;
            Status = status;
            IsActivated = !definition.RequiresActivation;
        }

        public ObstacleDefinition Definition { get; }

        public string Id => Definition.Id;

        public int MaximumHealth => Definition.MaximumHealth;

        public string RewardId => Definition.RewardId;

        public string RewardEffectId => Definition.RewardEffectId;

        public int RewardMagnitude => Definition.RewardMagnitude;

        public bool IsActivated { get; private set; }

        public int CurrentHealth { get; private set; }

        public ObstacleStatus Status { get; private set; }

        internal bool ApplyDamage(int damage)
        {
            CurrentHealth = Math.Max(0, CurrentHealth - damage);
            if (CurrentHealth > 0)
            {
                return false;
            }

            Status = ObstacleStatus.Destroyed;
            return true;
        }

        internal void SetStatus(ObstacleStatus status)
        {
            Status = status;
        }

        internal void Activate()
        {
            IsActivated = true;
        }
    }
}
