using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Generation
{
    public sealed class RunContentDefinition
    {
        internal RunContentDefinition(
            RunEventKind kind,
            string contentId,
            int baseHitPoints,
            double baseSpeed,
            int rowCount,
            string rewardOrEffectId,
            int durationSeconds,
            bool scaleHealth,
            bool scaleSpeed)
        {
            Kind = kind;
            ContentId = contentId;
            BaseHitPoints = baseHitPoints;
            BaseSpeed = baseSpeed;
            RowCount = rowCount;
            RewardOrEffectId = rewardOrEffectId;
            DurationSeconds = durationSeconds;
            ScaleHealth = scaleHealth;
            ScaleSpeed = scaleSpeed;
        }

        public RunEventKind Kind { get; }

        public string ContentId { get; }

        public int BaseHitPoints { get; }

        public double BaseSpeed { get; }

        public int RowCount { get; }

        public string RewardOrEffectId { get; }

        public int DurationSeconds { get; }

        internal bool ScaleHealth { get; }

        internal bool ScaleSpeed { get; }

        public RunEventCard CreateCard(
            int threatCost,
            int rewardValue,
            int scheduledStartSeconds,
            double difficulty)
        {
            if (difficulty <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            var healthScale = ScaleHealth
                ? Math.Max(0.85d, difficulty)
                : 1.0d;
            var speedScale = ScaleSpeed
                ? Math.Min(1.35d, Math.Sqrt(difficulty))
                : 1.0d;
            var hitPoints = Math.Max(
                1,
                (int)Math.Round(
                    BaseHitPoints * healthScale,
                    MidpointRounding.AwayFromZero));

            return new RunEventCard(
                Kind,
                ContentId,
                threatCost,
                rewardValue,
                DurationSeconds,
                hitPoints,
                BaseSpeed * speedScale,
                RowCount,
                RewardOrEffectId,
                scheduledStartSeconds);
        }
    }

    public static class RunContentCatalog
    {
        private static readonly IReadOnlyDictionary<string, RunContentDefinition>
            Definitions = CreateDefinitions();

        public static RunContentDefinition Get(
            RunEventKind kind,
            string contentId)
        {
            if (string.IsNullOrWhiteSpace(contentId))
            {
                throw new ArgumentException(
                    "A content id is required.",
                    nameof(contentId));
            }

            RunContentDefinition definition;
            if (!Definitions.TryGetValue(contentId, out definition) ||
                definition.Kind != kind)
            {
                throw new ArgumentException(
                    "No complete run content definition is registered for " +
                    kind + ":" + contentId + ".",
                    nameof(contentId));
            }

            return definition;
        }

        public static RunEventCard CreateCard(
            RunEventKind kind,
            string contentId,
            int threatCost,
            int rewardValue,
            int scheduledStartSeconds,
            double difficulty)
        {
            return Get(kind, contentId).CreateCard(
                threatCost,
                rewardValue,
                scheduledStartSeconds,
                difficulty);
        }

        private static IReadOnlyDictionary<string, RunContentDefinition>
            CreateDefinitions()
        {
            var definitions = new Dictionary<string, RunContentDefinition>(
                StringComparer.Ordinal);
            Add(definitions, RunEventKind.EnemyEncounter, "enemy_basic", 32, 1.00d, 1, "none", 8, true, true);
            Add(definitions, RunEventKind.EnemyEncounter, "enemy_elite", 52, 1.08d, 1, "none", 9, true, true);
            Add(definitions, RunEventKind.EnemyEncounter, "enemy_mixed", 44, 1.04d, 2, "none", 10, true, true);
            Add(definitions, RunEventKind.ObstacleReward, "obstacle_basic", 180, 0.55d, 1, "reward_fire_rate", 7, true, false);
            Add(definitions, RunEventKind.ObstacleReward, "obstacle_relic", 260, 0.45d, 1, "penetration_plus", 8, true, false);
            Add(definitions, RunEventKind.BuffGate, "gate_damage", 1, 0.60d, 1, "gate_attack", 7, false, false);
            Add(definitions, RunEventKind.BuffGate, "gate_fire_rate", 1, 0.60d, 1, "reward_fire_rate", 7, false, false);
            Add(definitions, RunEventKind.BuffGate, "gate_pierce", 1, 0.60d, 1, "penetration_plus", 7, false, false);
            Add(definitions, RunEventKind.CombatBuffPickup, "combat_attack_plus_2", 1, 0.85d, 1, "attack_plus_2", 4, false, false);
            Add(definitions, RunEventKind.CombatBuffPickup, "combat_people_plus_1", 1, 0.85d, 1, "people_plus_1", 4, false, false);
            Add(definitions, RunEventKind.CombatBuffPickup, "combat_reward_fire_rate", 1, 0.85d, 1, "reward_fire_rate", 4, false, false);
            Add(definitions, RunEventKind.FinaleBoss, "boss_warden", 520, 0.72d, 1, "none", 9, true, true);
            Add(definitions, RunEventKind.FinaleBoss, "boss_charger", 430, 0.92d, 1, "none", 8, true, true);
            Add(definitions, RunEventKind.EnemyEncounter, "safe_enemy", 30, 1.00d, 1, "none", 8, true, true);
            Add(definitions, RunEventKind.ObstacleReward, "safe_obstacle", 160, 0.50d, 1, "reward_fire_rate", 7, true, false);
            Add(definitions, RunEventKind.BuffGate, "safe_gate", 1, 0.60d, 1, "gate_attack", 7, false, false);
            Add(definitions, RunEventKind.FinaleBoss, "safe_boss", 450, 0.80d, 1, "none", 9, true, true);
            return definitions;
        }

        private static void Add(
            IDictionary<string, RunContentDefinition> definitions,
            RunEventKind kind,
            string contentId,
            int baseHitPoints,
            double baseSpeed,
            int rowCount,
            string rewardOrEffectId,
            int durationSeconds,
            bool scaleHealth,
            bool scaleSpeed)
        {
            definitions.Add(
                contentId,
                new RunContentDefinition(
                    kind,
                    contentId,
                    baseHitPoints,
                    baseSpeed,
                    rowCount,
                    rewardOrEffectId,
                    durationSeconds,
                    scaleHealth,
                    scaleSpeed));
        }
    }
}
