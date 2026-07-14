using System;
using GuardBridge.Core.Generation;

namespace GuardBridge.Core.Combat
{
    public sealed class ObstacleDefinition
    {
        public ObstacleDefinition(string id, int maximumHealth, string rewardId)
            : this(id, maximumHealth, rewardId, null, 0, false)
        {
        }

        public ObstacleDefinition(
            string id,
            int maximumHealth,
            string rewardId,
            string rewardEffectId,
            int rewardMagnitude,
            bool requiresActivation)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An obstacle id is required.", nameof(id));
            }

            if (maximumHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            }

            if (string.IsNullOrWhiteSpace(rewardId))
            {
                throw new ArgumentException("A reward id is required.", nameof(rewardId));
            }

            if (rewardEffectId != null && string.IsNullOrWhiteSpace(rewardEffectId))
            {
                throw new ArgumentException(
                    "A configured reward effect id cannot be blank.",
                    nameof(rewardEffectId));
            }

            if (rewardMagnitude < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rewardMagnitude));
            }

            Id = id;
            MaximumHealth = maximumHealth;
            RewardId = rewardId;
            RewardEffectId = rewardEffectId;
            RewardMagnitude = rewardMagnitude;
            RequiresActivation = requiresActivation;
        }

        public string Id { get; }

        public int MaximumHealth { get; }

        public string RewardId { get; }

        public string RewardEffectId { get; }

        public int RewardMagnitude { get; }

        public bool RequiresActivation { get; }

        public static ObstacleDefinition FromCard(RunEventCard card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (card.Kind != RunEventKind.ObstacleReward)
            {
                throw new ArgumentException(
                    "Only obstacle reward cards create left-lane obstacles.",
                    nameof(card));
            }

            return new ObstacleDefinition(
                BuildRecipeObstacleId(card),
                card.HitPoints,
                card.ContentId,
                card.RewardOrEffectId,
                card.RewardValue,
                true);
        }

        public static string BuildRecipeObstacleId(RunEventCard card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            return card.ContentId + "@" + card.ScheduledStartSeconds;
        }
    }
}
