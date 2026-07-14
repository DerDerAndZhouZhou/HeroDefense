using System;
using System.Collections.Generic;
using GuardBridge.Core.Difficulty;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Generation
{
    public sealed class RunGenerator
    {
        private const int MaxGenerationAttempts = 32;
        private const int RopePhaseDurationSeconds = 10;
        private readonly ContentPoolCatalog _catalog;

        public RunGenerator(ContentPoolCatalog catalog)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public RunRecipe Generate(
            string saveId,
            string buildVersion,
            PlayerProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var baseSeed = DeterministicSeed.From(
                saveId,
                progress.ChallengeCount,
                buildVersion);
            var difficultySnapshot = DifficultyDirector.Calculate(progress);

            for (var attempt = 0; attempt < MaxGenerationAttempts; attempt++)
            {
                var attemptSeed = unchecked(
                    (int)((uint)baseSeed + (uint)attempt * 0x9E3779B9u));
                RunRecipe recipe;
                if (TryBuild(
                    attemptSeed,
                    progress,
                    difficultySnapshot,
                    out recipe))
                {
                    return recipe;
                }
            }

            return BuildSafeFallback(baseSeed, difficultySnapshot);
        }

        private bool TryBuild(
            int seed,
            PlayerProgress progress,
            double difficulty,
            out RunRecipe recipe)
        {
            recipe = null;
            var ropeEntries = _catalog.GetUnlocked(RunEventKind.RopeBuff, progress);
            var finaleEntries = _catalog.GetUnlocked(RunEventKind.FinaleBoss, progress);
            var bridgeEntries = new List<ContentPoolEntry>();
            bridgeEntries.AddRange(_catalog.GetUnlocked(RunEventKind.EnemyEncounter, progress));
            bridgeEntries.AddRange(_catalog.GetUnlocked(RunEventKind.ObstacleReward, progress));
            bridgeEntries.AddRange(_catalog.GetUnlocked(RunEventKind.BuffGate, progress));
            bridgeEntries.AddRange(_catalog.GetUnlocked(RunEventKind.CombatBuffPickup, progress));
            if (ropeEntries.Count < 2 || finaleEntries.Count == 0 || bridgeEntries.Count == 0)
            {
                return false;
            }

            var random = new DeterministicRandom(seed);
            var targetDuration = 70 + random.NextInt(0, 21);
            var totalThreatBudget = RoundToInt(80.0d * difficulty);
            var totalRewardBudget = RoundToInt(36.0d / difficulty + 12.0d);
            var minimumFinaleThreat = (int)Math.Ceiling(totalThreatBudget * 0.20d);
            var maximumFinaleThreat = (int)Math.Floor(totalThreatBudget * 0.25d);
            if (maximumFinaleThreat < minimumFinaleThreat)
            {
                return false;
            }

            var finaleEntry = SelectWeighted(finaleEntries, random);
            var finaleThreat = random.NextInt(
                minimumFinaleThreat,
                maximumFinaleThreat + 1);

            List<RopeBuffChoice> ropeChoices;
            if (!TrySelectRopeChoices(ropeEntries, random, out ropeChoices))
            {
                return false;
            }

            var bridgeThreatBudget = totalThreatBudget - finaleThreat;
            var remainingThreat = bridgeThreatBudget;
            var remainingReward = totalRewardBudget;
            var desiredBridgeDuration = targetDuration -
                                        RopePhaseDurationSeconds -
                                        finaleEntry.DurationSeconds;
            var maximumBridgeDuration = 90 -
                                        RopePhaseDurationSeconds -
                                        finaleEntry.DurationSeconds;
            var bridgeDuration = 0;
            var bridgeEvents = new List<RunEventCard>();
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var hasEnemyEncounter = false;
            var requiresEnemyAfterCombatBuff = false;

            while ((bridgeDuration < desiredBridgeDuration ||
                    requiresEnemyAfterCombatBuff) &&
                   bridgeEvents.Count < 12)
            {
                var candidates = new List<ContentPoolEntry>();
                for (var index = 0; index < bridgeEntries.Count; index++)
                {
                    var candidate = bridgeEntries[index];
                    int existingCount;
                    counts.TryGetValue(candidate.Id, out existingCount);
                    if (existingCount >= candidate.MaxPerRun ||
                        candidate.ThreatCost > remainingThreat ||
                        candidate.RewardValue > remainingReward ||
                        bridgeDuration + candidate.DurationSeconds > maximumBridgeDuration ||
                        (requiresEnemyAfterCombatBuff &&
                         candidate.Kind != RunEventKind.EnemyEncounter) ||
                        (candidate.Kind == RunEventKind.BuffGate &&
                         !hasEnemyEncounter) ||
                        (candidate.Kind == RunEventKind.CombatBuffPickup &&
                         !CanPlaceCombatBuffBetweenEnemies(
                             candidate,
                             bridgeEntries,
                             bridgeEvents,
                             counts,
                             remainingThreat,
                             remainingReward,
                             bridgeDuration,
                             maximumBridgeDuration)) ||
                        WouldCreateThirdRepeat(bridgeEvents, candidate.Id))
                    {
                        continue;
                    }

                    candidates.Add(candidate);
                }

                if (candidates.Count == 0)
                {
                    break;
                }

                var selected = SelectWeighted(candidates, random);
                bridgeEvents.Add(ToCard(
                    selected,
                    selected.ThreatCost,
                    difficulty,
                    RopePhaseDurationSeconds + bridgeDuration));
                remainingThreat -= selected.ThreatCost;
                remainingReward -= selected.RewardValue;
                bridgeDuration += selected.DurationSeconds;
                if (selected.Kind == RunEventKind.EnemyEncounter)
                {
                    hasEnemyEncounter = true;
                }
                requiresEnemyAfterCombatBuff =
                    selected.Kind == RunEventKind.CombatBuffPickup;

                int count;
                counts.TryGetValue(selected.Id, out count);
                counts[selected.Id] = count + 1;
            }

            var predictedDuration = RopePhaseDurationSeconds +
                                    bridgeDuration +
                                    finaleEntry.DurationSeconds;
            if (requiresEnemyAfterCombatBuff ||
                bridgeEvents.Count < 4 ||
                predictedDuration < 70 ||
                predictedDuration > 90)
            {
                return false;
            }

            var finale = ToCard(
                finaleEntry,
                finaleThreat,
                difficulty,
                RopePhaseDurationSeconds + bridgeDuration);
            recipe = new RunRecipe(
                seed,
                difficulty,
                targetDuration,
                totalThreatBudget,
                totalRewardBudget,
                ropeChoices,
                bridgeEvents,
                finale,
                false);
            return recipe.ConsumedThreat <= recipe.TotalThreatBudget &&
                   recipe.ConsumedReward <= recipe.TotalRewardBudget;
        }

        private static bool TrySelectRopeChoices(
            List<ContentPoolEntry> entries,
            DeterministicRandom random,
            out List<RopeBuffChoice> choices)
        {
            choices = new List<RopeBuffChoice>(3);
            var previousLeft = new List<string>(3);
            var previousRight = new List<string>(3);
            for (var choiceIndex = 0; choiceIndex < 3; choiceIndex++)
            {
                var leftCandidates = FilterRopeCandidates(entries, previousLeft, null);
                if (leftCandidates.Count == 0)
                {
                    return false;
                }

                var left = SelectWeighted(leftCandidates, random);
                var rightCandidates = FilterRopeCandidates(entries, previousRight, left.Id);
                if (rightCandidates.Count == 0)
                {
                    return false;
                }

                var right = SelectWeighted(rightCandidates, random);
                choices.Add(new RopeBuffChoice(left.Id, right.Id));
                previousLeft.Add(left.Id);
                previousRight.Add(right.Id);
            }

            return true;
        }

        private static List<ContentPoolEntry> FilterRopeCandidates(
            List<ContentPoolEntry> entries,
            List<string> history,
            string excludedId)
        {
            var candidates = new List<ContentPoolEntry>();
            for (var index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                if (string.Equals(entry.Id, excludedId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (history.Count >= 2 &&
                    string.Equals(history[history.Count - 1], entry.Id, StringComparison.Ordinal) &&
                    string.Equals(history[history.Count - 2], entry.Id, StringComparison.Ordinal))
                {
                    continue;
                }

                candidates.Add(entry);
            }

            return candidates;
        }

        private static bool WouldCreateThirdRepeat(
            List<RunEventCard> events,
            string contentId)
        {
            return events.Count >= 2 &&
                   string.Equals(events[events.Count - 1].ContentId, contentId, StringComparison.Ordinal) &&
                   string.Equals(events[events.Count - 2].ContentId, contentId, StringComparison.Ordinal);
        }

        private static bool CanPlaceCombatBuffBetweenEnemies(
            ContentPoolEntry combatBuff,
            List<ContentPoolEntry> bridgeEntries,
            List<RunEventCard> events,
            Dictionary<string, int> counts,
            int remainingThreat,
            int remainingReward,
            int bridgeDuration,
            int maximumBridgeDuration)
        {
            if (events.Count == 0 ||
                events[events.Count - 1].Kind != RunEventKind.EnemyEncounter ||
                events.Count > 10)
            {
                return false;
            }

            for (var index = 0; index < bridgeEntries.Count; index++)
            {
                var enemy = bridgeEntries[index];
                if (enemy.Kind != RunEventKind.EnemyEncounter)
                {
                    continue;
                }

                int existingCount;
                counts.TryGetValue(enemy.Id, out existingCount);
                if (existingCount < enemy.MaxPerRun &&
                    combatBuff.ThreatCost + enemy.ThreatCost <= remainingThreat &&
                    combatBuff.RewardValue + enemy.RewardValue <= remainingReward &&
                    bridgeDuration + combatBuff.DurationSeconds +
                    enemy.DurationSeconds <= maximumBridgeDuration)
                {
                    return true;
                }
            }

            return false;
        }

        private static ContentPoolEntry SelectWeighted(
            List<ContentPoolEntry> candidates,
            DeterministicRandom random)
        {
            var totalWeight = 0.0d;
            for (var index = 0; index < candidates.Count; index++)
            {
                totalWeight += candidates[index].Weight;
            }

            var roll = random.NextUnit() * totalWeight;
            var accumulated = 0.0d;
            for (var index = 0; index < candidates.Count; index++)
            {
                accumulated += candidates[index].Weight;
                if (roll < accumulated)
                {
                    return candidates[index];
                }
            }

            return candidates[candidates.Count - 1];
        }

        private static RunEventCard ToCard(
            ContentPoolEntry entry,
            int threatCost,
            double difficulty,
            int scheduledStartSeconds)
        {
            var definition = RunContentCatalog.Get(entry.Kind, entry.Id);
            if (definition.DurationSeconds != entry.DurationSeconds)
            {
                throw new InvalidOperationException(
                    "Content pool duration differs from the registered definition: " +
                    entry.Id);
            }

            return definition.CreateCard(
                threatCost,
                entry.RewardValue,
                scheduledStartSeconds,
                difficulty);
        }

        private static RunRecipe BuildSafeFallback(
            int seed,
            double difficulty)
        {
            var totalThreatBudget = RoundToInt(80.0d * difficulty);
            var totalRewardBudget = RoundToInt(36.0d / difficulty + 12.0d);
            var finaleThreat = (int)Math.Ceiling(totalThreatBudget * 0.20d);
            var ropeChoices = new[]
            {
                new RopeBuffChoice("attack_x2", "attack_plus_2"),
                new RopeBuffChoice("people_plus_1", "attack_plus_2"),
                new RopeBuffChoice("attack_plus_2", "attack_x2")
            };
            var bridgeEntries = new[]
            {
                new ContentPoolEntry("safe_enemy", RunEventKind.EnemyEncounter, 1d, 10, 0, 8, 0, 0, 4),
                new ContentPoolEntry("safe_obstacle", RunEventKind.ObstacleReward, 1d, 2, 5, 7, 0, 0, 3),
                new ContentPoolEntry("safe_enemy", RunEventKind.EnemyEncounter, 1d, 10, 0, 8, 0, 0, 4),
                new ContentPoolEntry("safe_gate", RunEventKind.BuffGate, 1d, 0, 5, 7, 0, 0, 1),
                new ContentPoolEntry("safe_obstacle", RunEventKind.ObstacleReward, 1d, 2, 5, 7, 0, 0, 3),
                new ContentPoolEntry("safe_enemy", RunEventKind.EnemyEncounter, 1d, 10, 0, 8, 0, 0, 4),
                new ContentPoolEntry("safe_obstacle", RunEventKind.ObstacleReward, 1d, 2, 5, 7, 0, 0, 3),
                new ContentPoolEntry("safe_enemy", RunEventKind.EnemyEncounter, 1d, 10, 0, 8, 0, 0, 4)
            };
            var bridgeEvents = new List<RunEventCard>(bridgeEntries.Length);
            var scheduledStart = RopePhaseDurationSeconds;
            for (var index = 0; index < bridgeEntries.Length; index++)
            {
                var entry = bridgeEntries[index];
                bridgeEvents.Add(ToCard(
                    entry,
                    entry.ThreatCost,
                    difficulty,
                    scheduledStart));
                scheduledStart += entry.DurationSeconds;
            }

            var finaleEntry = new ContentPoolEntry(
                "safe_boss",
                RunEventKind.FinaleBoss,
                1d,
                0,
                0,
                9,
                0,
                0,
                1);
            var finale = ToCard(
                finaleEntry,
                finaleThreat,
                difficulty,
                scheduledStart);

            return new RunRecipe(
                seed,
                difficulty,
                76,
                totalThreatBudget,
                totalRewardBudget,
                ropeChoices,
                bridgeEvents,
                finale,
                true);
        }

        private static int RoundToInt(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }
}
