using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace GuardBridge.Core.Generation
{
    public sealed class RopeBuffChoice
    {
        public RopeBuffChoice(string leftBuffId, string rightBuffId)
        {
            if (string.IsNullOrWhiteSpace(leftBuffId))
            {
                throw new ArgumentException("A left buff id is required.", nameof(leftBuffId));
            }

            if (string.IsNullOrWhiteSpace(rightBuffId))
            {
                throw new ArgumentException("A right buff id is required.", nameof(rightBuffId));
            }

            if (string.Equals(leftBuffId, rightBuffId, StringComparison.Ordinal))
            {
                throw new ArgumentException("A rope choice must offer two different buffs.");
            }

            LeftBuffId = leftBuffId;
            RightBuffId = rightBuffId;
        }

        public string LeftBuffId { get; }

        public string RightBuffId { get; }
    }

    public sealed class RunEventCard
    {
        internal RunEventCard(
            RunEventKind kind,
            string contentId,
            int threatCost,
            int rewardValue,
            int durationSeconds,
            int hitPoints,
            double speed,
            int rowCount,
            string rewardOrEffectId,
            int scheduledStartSeconds)
        {
            if (string.IsNullOrWhiteSpace(contentId))
            {
                throw new ArgumentException("A content id is required.", nameof(contentId));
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

            if (hitPoints <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(hitPoints));
            }

            if (speed <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(speed));
            }

            if (rowCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rowCount));
            }

            if (string.IsNullOrWhiteSpace(rewardOrEffectId))
            {
                throw new ArgumentException(
                    "A reward or effect id is required.",
                    nameof(rewardOrEffectId));
            }

            if (scheduledStartSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(scheduledStartSeconds));
            }

            Kind = kind;
            ContentId = contentId;
            ThreatCost = threatCost;
            RewardValue = rewardValue;
            DurationSeconds = durationSeconds;
            HitPoints = hitPoints;
            Speed = speed;
            RowCount = rowCount;
            RewardOrEffectId = rewardOrEffectId;
            ScheduledStartSeconds = scheduledStartSeconds;
        }

        public RunEventKind Kind { get; }

        public string ContentId { get; }

        public int ThreatCost { get; }

        public int RewardValue { get; }

        public int DurationSeconds { get; }

        public int HitPoints { get; }

        public double Speed { get; }

        public int RowCount { get; }

        public string RewardOrEffectId { get; }

        public int ScheduledStartSeconds { get; }

    }

    public sealed class RunRecipe
    {
        private readonly ReadOnlyCollection<RopeBuffChoice> _ropeChoices;
        private readonly ReadOnlyCollection<RunEventCard> _bridgeEvents;

        public RunRecipe(
            int seed,
            double difficulty,
            int targetDurationSeconds,
            int totalThreatBudget,
            int totalRewardBudget,
            IEnumerable<RopeBuffChoice> ropeChoices,
            IEnumerable<RunEventCard> bridgeEvents,
            RunEventCard finale,
            bool usedFallback)
        {
            if (difficulty <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            if (targetDurationSeconds < 70 || targetDurationSeconds > 90)
            {
                throw new ArgumentOutOfRangeException(nameof(targetDurationSeconds));
            }

            if (totalThreatBudget <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalThreatBudget));
            }

            if (totalRewardBudget < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalRewardBudget));
            }

            if (ropeChoices == null)
            {
                throw new ArgumentNullException(nameof(ropeChoices));
            }

            if (bridgeEvents == null)
            {
                throw new ArgumentNullException(nameof(bridgeEvents));
            }

            if (finale == null || finale.Kind != RunEventKind.FinaleBoss)
            {
                throw new ArgumentException("A finale boss card is required.", nameof(finale));
            }

            Seed = seed;
            Difficulty = difficulty;
            TargetDurationSeconds = targetDurationSeconds;
            TotalThreatBudget = totalThreatBudget;
            TotalRewardBudget = totalRewardBudget;
            _ropeChoices = new List<RopeBuffChoice>(ropeChoices).AsReadOnly();
            var eventCopy = new List<RunEventCard>(bridgeEvents);
            ValidateSchedule(eventCopy, finale);
            _bridgeEvents = eventCopy.AsReadOnly();
            Finale = finale;
            UsedFallback = usedFallback;
        }

        public int Seed { get; }

        public double Difficulty { get; }

        public int TargetDurationSeconds { get; }

        public int TotalThreatBudget { get; }

        public int TotalRewardBudget { get; }

        public IReadOnlyList<RopeBuffChoice> RopeChoices => _ropeChoices;

        public IReadOnlyList<RunEventCard> BridgeEvents => _bridgeEvents;

        public RunEventCard Finale { get; }

        public bool UsedFallback { get; }

        public int PredictedDurationSeconds =>
            Finale.ScheduledStartSeconds + Finale.DurationSeconds;

        public int ConsumedThreat
        {
            get
            {
                var total = Finale.ThreatCost;
                for (var index = 0; index < _bridgeEvents.Count; index++)
                {
                    total += _bridgeEvents[index].ThreatCost;
                }

                return total;
            }
        }

        public int ConsumedReward
        {
            get
            {
                var total = 0;
                for (var index = 0; index < _bridgeEvents.Count; index++)
                {
                    total += _bridgeEvents[index].RewardValue;
                }

                return total;
            }
        }

        public string ToDeterministicSummary()
        {
            var builder = new StringBuilder(512);
            builder.Append("seed=").Append(Seed)
                .Append(";difficulty=")
                .Append(Difficulty.ToString("0.000000", CultureInfo.InvariantCulture))
                .Append(";target=").Append(TargetDurationSeconds)
                .Append(";threat=").Append(TotalThreatBudget)
                .Append(";reward=").Append(TotalRewardBudget)
                .Append(";fallback=").Append(UsedFallback ? '1' : '0')
                .Append(";rope=");

            for (var index = 0; index < _ropeChoices.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                builder.Append(_ropeChoices[index].LeftBuffId)
                    .Append('/')
                    .Append(_ropeChoices[index].RightBuffId);
            }

            builder.Append(";events=");
            for (var index = 0; index < _bridgeEvents.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                AppendCard(builder, _bridgeEvents[index]);
            }

            builder.Append(";finale=");
            AppendCard(builder, Finale);
            return builder.ToString();
        }

        private static void AppendCard(StringBuilder builder, RunEventCard card)
        {
            builder.Append((int)card.Kind)
                .Append(':').Append(card.ContentId)
                .Append(':').Append(card.ThreatCost)
                .Append(':').Append(card.RewardValue)
                .Append(':').Append(card.DurationSeconds)
                .Append(':').Append(card.HitPoints)
                .Append(':')
                .Append(card.Speed.ToString("0.000000", CultureInfo.InvariantCulture))
                .Append(':').Append(card.RowCount)
                .Append(':').Append(card.RewardOrEffectId)
                .Append(':').Append(card.ScheduledStartSeconds);
        }

        private static void ValidateSchedule(
            List<RunEventCard> bridgeEvents,
            RunEventCard finale)
        {
            var previousEnd = 0;
            var precedingEnemyClear = 0;
            var hasPrecedingEnemy = false;
            for (var index = 0; index < bridgeEvents.Count; index++)
            {
                var card = bridgeEvents[index];
                if (card == null)
                {
                    throw new ArgumentException(
                        "Bridge event cards cannot be null.",
                        nameof(bridgeEvents));
                }

                if (card.Kind == RunEventKind.FinaleBoss)
                {
                    throw new ArgumentException(
                        "The recipe must contain exactly one finale.",
                        nameof(bridgeEvents));
                }

                if (card.ScheduledStartSeconds < previousEnd)
                {
                    throw new ArgumentException(
                        "Bridge events cannot overlap.",
                        nameof(bridgeEvents));
                }

                if (card.Kind == RunEventKind.BuffGate &&
                    (!hasPrecedingEnemy ||
                     card.ScheduledStartSeconds < precedingEnemyClear))
                {
                    throw new ArgumentException(
                        "A gate cannot precede natural enemy clearance.",
                        nameof(bridgeEvents));
                }

                previousEnd = card.ScheduledStartSeconds +
                    card.DurationSeconds;
                if (card.Kind == RunEventKind.EnemyEncounter)
                {
                    precedingEnemyClear = previousEnd;
                    hasPrecedingEnemy = true;
                }
            }

            if (finale.ScheduledStartSeconds < previousEnd)
            {
                throw new ArgumentException(
                    "The finale cannot overlap bridge events.",
                    nameof(finale));
            }

            var predictedDuration = finale.ScheduledStartSeconds +
                finale.DurationSeconds;
            if (predictedDuration < 70 || predictedDuration > 90)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(finale),
                    "Predicted run duration must be within 70..90 seconds.");
            }
        }
    }
}
