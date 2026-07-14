using System.Collections.Generic;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Effects;
using GuardBridge.Core.Progress;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class RunGeneratorTests
    {
        [Test]
        public void RunEventKind_AppendsCombatBuffPickupWithoutRenumberingExistingKinds()
        {
            Assert.That((int)RunEventKind.RopeBuff, Is.EqualTo(0));
            Assert.That((int)RunEventKind.EnemyEncounter, Is.EqualTo(1));
            Assert.That((int)RunEventKind.ObstacleReward, Is.EqualTo(2));
            Assert.That((int)RunEventKind.BuffGate, Is.EqualTo(3));
            Assert.That((int)RunEventKind.FinaleBoss, Is.EqualTo(4));
            Assert.That((int)RunEventKind.CombatBuffPickup, Is.EqualTo(5));
        }

        [Test]
        public void FoundationCatalog_RegistersThreeTypedCombatBuffPickups()
        {
            var catalog = ContentPoolCatalog.CreateFoundationDefault();
            var effects = new HashSet<string>();
            foreach (var entry in catalog.Entries)
            {
                if (entry.Kind != RunEventKind.CombatBuffPickup)
                {
                    continue;
                }

                var definition = RunContentCatalog.Get(entry.Kind, entry.Id);
                Assert.That(definition.DurationSeconds, Is.EqualTo(entry.DurationSeconds));
                effects.Add(definition.RewardOrEffectId);
            }

            Assert.That(effects, Is.EquivalentTo(new[]
            {
                "attack_plus_2",
                "people_plus_1",
                "reward_fire_rate"
            }));
        }

        [Test]
        public void Generate_CombatBuffPickupsAreDeterministicAndBetweenEnemyEncounters()
        {
            var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());
            var seenEffects = new HashSet<string>();
            for (var sample = 0; sample < 512; sample++)
            {
                var saveId = "combat-pickup-seed-" + sample;
                var progress = new PlayerProgress(12, 6, BuildRecentSample(12, 6));
                var recipe = generator.Generate(saveId, "foundation-1", progress);
                var repeated = generator.Generate(saveId, "foundation-1", progress);
                Assert.That(repeated.ToDeterministicSummary(),
                    Is.EqualTo(recipe.ToDeterministicSummary()));

                for (var index = 0; index < recipe.BridgeEvents.Count; index++)
                {
                    var card = recipe.BridgeEvents[index];
                    if (card.Kind != RunEventKind.CombatBuffPickup)
                    {
                        continue;
                    }

                    seenEffects.Add(card.RewardOrEffectId);
                    Assert.That(index, Is.GreaterThan(0), card.ContentId);
                    Assert.That(index, Is.LessThan(recipe.BridgeEvents.Count - 1),
                        card.ContentId);
                    Assert.That(recipe.BridgeEvents[index - 1].Kind,
                        Is.EqualTo(RunEventKind.EnemyEncounter), card.ContentId);
                    Assert.That(recipe.BridgeEvents[index + 1].Kind,
                        Is.EqualTo(RunEventKind.EnemyEncounter), card.ContentId);
                    Assert.That(card.ScheduledStartSeconds,
                        Is.GreaterThanOrEqualTo(
                            recipe.BridgeEvents[index - 1].ScheduledStartSeconds +
                            recipe.BridgeEvents[index - 1].DurationSeconds));
                    Assert.That(recipe.BridgeEvents[index + 1].ScheduledStartSeconds,
                        Is.GreaterThanOrEqualTo(
                            card.ScheduledStartSeconds + card.DurationSeconds));
                }
            }

            Assert.That(seenEffects, Is.EquivalentTo(new[]
            {
                "attack_plus_2",
                "people_plus_1",
                "reward_fire_rate"
            }));
        }

        [Test]
        public void Generate_CombatBuffPoolPreservesGateClearFinaleAndDurationRules()
        {
            var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());
            for (var sample = 0; sample < 256; sample++)
            {
                var recipe = generator.Generate(
                    "combat-gate-regression-" + sample,
                    "foundation-1",
                    new PlayerProgress(sample % 24, sample % 8));
                var hasEnemy = false;
                var enemyClearSeconds = 0;
                var finaleCount = 1;
                foreach (var card in recipe.BridgeEvents)
                {
                    if (card.Kind == RunEventKind.FinaleBoss)
                    {
                        finaleCount++;
                    }

                    if (card.Kind == RunEventKind.EnemyEncounter)
                    {
                        hasEnemy = true;
                        enemyClearSeconds = card.ScheduledStartSeconds +
                            card.DurationSeconds;
                    }
                    else if (card.Kind == RunEventKind.BuffGate)
                    {
                        Assert.That(hasEnemy, Is.True);
                        Assert.That(card.ScheduledStartSeconds,
                            Is.GreaterThanOrEqualTo(enemyClearSeconds));
                    }
                }

                Assert.That(finaleCount, Is.EqualTo(1));
                Assert.That(recipe.Finale.Kind, Is.EqualTo(RunEventKind.FinaleBoss));
                Assert.That(recipe.PredictedDurationSeconds, Is.InRange(70, 90));
            }
        }

        [Test]
        public void FoundationGeneratedOpeningIds_AllExecuteThroughDefaultPipeline()
        {
            var catalog = ContentPoolCatalog.CreateFoundationDefault();
            foreach (var entry in catalog.Entries)
            {
                if (entry.Kind != RunEventKind.RopeBuff)
                {
                    continue;
                }

                var context = RunContext.CreateDefault();
                Assert.DoesNotThrow(() =>
                    BuffEffectPipeline.CreateDefault(context).Apply(entry.Id, 1),
                    entry.Id);
            }

            var fallback = new RunGenerator(new ContentPoolCatalog(new[]
            {
                new ContentPoolEntry("attack_x2", RunEventKind.RopeBuff, 1d, 0, 0, 0, 0, 0, 1)
            })).Generate("fallback-effects", "foundation-1", new PlayerProgress());
            foreach (var choice in fallback.RopeChoices)
            {
                var context = RunContext.CreateDefault();
                var pipeline = BuffEffectPipeline.CreateDefault(context);
                Assert.DoesNotThrow(() => pipeline.Apply(choice.LeftBuffId, 1));
                Assert.DoesNotThrow(() => pipeline.Apply(choice.RightBuffId, 1));
            }
        }

        [Test]
        public void Generate_SameIdentityProducesSameSummary()
        {
            var progress = new PlayerProgress(
                7,
                3,
                new[] { RunOutcome.Fail, RunOutcome.Win });
            var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());

            var first = generator.Generate("local-player", "foundation-1", progress);
            var second = generator.Generate("local-player", "foundation-1", progress);

            Assert.That(
                first.ToDeterministicSummary(),
                Is.EqualTo(second.ToDeterministicSummary()));
            Assert.That(first.TargetDurationSeconds, Is.InRange(70, 90));
            Assert.That(first.RopeChoices.Count, Is.EqualTo(3));
            Assert.That(first.Finale.Kind, Is.EqualTo(RunEventKind.FinaleBoss));
            Assert.That(first.ConsumedThreat, Is.LessThanOrEqualTo(first.TotalThreatBudget));
            Assert.That(
                first.Finale.ThreatCost / (double)first.TotalThreatBudget,
                Is.InRange(0.20d, 0.25d));
            Assert.That(first.UsedFallback, Is.False);
        }

        [Test]
        public void Generate_ChallengeCountChangesSeed()
        {
            var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());
            var early = generator.Generate(
                "local-player",
                "foundation-1",
                new PlayerProgress(7, 3));
            var later = generator.Generate(
                "local-player",
                "foundation-1",
                new PlayerProgress(8, 3));

            Assert.That(early.Seed, Is.Not.EqualTo(later.Seed));
            Assert.That(
                early.ToDeterministicSummary(),
                Is.Not.EqualTo(later.ToDeterministicSummary()));
        }

        [Test]
        public void Generate_NeverRepeatsSameBridgeEventThreeTimes()
        {
            var recipe = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault())
                .Generate("repeat-check", "foundation-1", new PlayerProgress(12, 6));

            for (var index = 2; index < recipe.BridgeEvents.Count; index++)
            {
                var current = recipe.BridgeEvents[index].ContentId;
                var previous = recipe.BridgeEvents[index - 1].ContentId;
                var beforePrevious = recipe.BridgeEvents[index - 2].ContentId;
                Assert.That(
                    current == previous && previous == beforePrevious,
                    Is.False,
                    "The same bridge event appeared three times in a row.");
            }
        }

        [Test]
        public void Generate_DoesNotUseLockedFoundationEntries()
        {
            var recipe = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault())
                .Generate("new-player", "foundation-1", new PlayerProgress(2, 0));
            var lockedIds = new HashSet<string>
            {
                "buff_multishot",
                "buff_gate_charge",
                "enemy_elite",
                "enemy_mixed",
                "obstacle_relic",
                "gate_fire_rate",
                "gate_pierce",
                "boss_charger"
            };

            foreach (var pair in recipe.RopeChoices)
            {
                Assert.That(lockedIds.Contains(pair.LeftBuffId), Is.False);
                Assert.That(lockedIds.Contains(pair.RightBuffId), Is.False);
            }

            foreach (var card in recipe.BridgeEvents)
            {
                Assert.That(lockedIds.Contains(card.ContentId), Is.False);
            }

            Assert.That(lockedIds.Contains(recipe.Finale.ContentId), Is.False);
        }

        [Test]
        public void Generate_UsesSafeFallbackWhenCatalogCannotBuildRecipe()
        {
            var incompleteCatalog = new ContentPoolCatalog(
                new[]
                {
                    new ContentPoolEntry(
                        "only_buff",
                        RunEventKind.RopeBuff,
                        1d,
                        0,
                        1,
                        0,
                        0,
                        0,
                        1),
                    new ContentPoolEntry(
                        "only_boss",
                        RunEventKind.FinaleBoss,
                        1d,
                        0,
                        0,
                        9,
                        0,
                        0,
                        1)
                });
            var recipe = new RunGenerator(incompleteCatalog)
                .Generate("fallback-player", "foundation-1", new PlayerProgress());

            Assert.That(recipe.UsedFallback, Is.True);
            Assert.That(recipe.TargetDurationSeconds, Is.EqualTo(76));
            Assert.That(recipe.RopeChoices.Count, Is.EqualTo(3));
            Assert.That(recipe.BridgeEvents.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(recipe.ConsumedThreat, Is.LessThanOrEqualTo(recipe.TotalThreatBudget));
        }

        [Test]
        public void Generate_DefaultCatalogStaysLegalAcrossProgressionSamples()
        {
            var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());
            for (var attempts = 0; attempts <= 40; attempts++)
            {
                var clearSamples = new HashSet<int> { 0, attempts / 2, attempts };
                foreach (var clears in clearSamples)
                {
                    var recent = BuildRecentSample(attempts, clears);
                    var progress = new PlayerProgress(attempts, clears, recent);
                    var recipe = generator.Generate(
                        "sample-player-" + attempts + "-" + clears,
                        "foundation-1",
                        progress);

                    Assert.That(recipe.UsedFallback, Is.False);
                    Assert.That(recipe.TargetDurationSeconds, Is.InRange(70, 90));
                    Assert.That(recipe.RopeChoices.Count, Is.EqualTo(3));
                    Assert.That(recipe.BridgeEvents.Count, Is.GreaterThanOrEqualTo(4));
                    Assert.That(recipe.ConsumedThreat, Is.LessThanOrEqualTo(recipe.TotalThreatBudget));
                    Assert.That(recipe.ConsumedReward, Is.LessThanOrEqualTo(recipe.TotalRewardBudget));
                    Assert.That(
                        recipe.Finale.ThreatCost / (double)recipe.TotalThreatBudget,
                        Is.InRange(0.20d, 0.25d));

                    var predictedDuration = 10 + recipe.Finale.DurationSeconds;
                    foreach (var card in recipe.BridgeEvents)
                    {
                        predictedDuration += card.DurationSeconds;
                    }

                    Assert.That(predictedDuration, Is.InRange(70, 90));
                    AssertRopeChoicesAreLegal(recipe.RopeChoices);
                }
            }
        }

        [Test]
        public void Generate_TwoHundredFiftySixProgressSeedPairsAreScheduledTypedAndImmutable()
        {
            var generator = new RunGenerator(ContentPoolCatalog.CreateFoundationDefault());
            var uniqueInputTuples = new HashSet<string>();
            var uniqueRecipeSeeds = new HashSet<int>();
            for (var sample = 0; sample < 256; sample++)
            {
                var attempts = sample % 32;
                var clears = attempts == 0 ? 0 : (sample * 7) % (attempts + 1);
                var progress = new PlayerProgress(
                    attempts,
                    clears,
                    BuildRecentSample(attempts, clears));
                var saveId = "recipe-seed-" + sample;
                var inputTuple = attempts + ":" + clears + ":" + saveId;
                Assert.That(uniqueInputTuples.Add(inputTuple), Is.True);
                var recipe = generator.Generate(
                    saveId,
                    "foundation-1",
                    progress);
                var immutableSummary = recipe.ToDeterministicSummary();
                var immutableDifficulty = recipe.Difficulty;

                var regenerated = generator.Generate(
                    saveId,
                    "foundation-1",
                    progress);
                Assert.That(regenerated.ToDeterministicSummary(),
                    Is.EqualTo(immutableSummary));
                Assert.That(uniqueRecipeSeeds.Add(recipe.Seed), Is.True,
                    "Recipe seed collision at sample " + sample);

                Assert.That(recipe.BridgeEvents,
                    Has.None.Property("Kind").EqualTo(RunEventKind.FinaleBoss));
                Assert.That(recipe.Finale.Kind, Is.EqualTo(RunEventKind.FinaleBoss));

                var accumulatedSeconds = 10;
                var precedingEnemyClearSeconds = 0;
                var hasPrecedingEnemy = false;
                foreach (var card in recipe.BridgeEvents)
                {
                    AssertTypedDefinition(card);
                    Assert.That(card.ScheduledStartSeconds,
                        Is.EqualTo(accumulatedSeconds));
                    if (card.Kind == RunEventKind.EnemyEncounter)
                    {
                        hasPrecedingEnemy = true;
                        precedingEnemyClearSeconds = card.ScheduledStartSeconds +
                            card.DurationSeconds;
                    }
                    else if (card.Kind == RunEventKind.BuffGate)
                    {
                        Assert.That(hasPrecedingEnemy, Is.True);
                        Assert.That(card.ScheduledStartSeconds,
                            Is.GreaterThanOrEqualTo(precedingEnemyClearSeconds));
                    }

                    accumulatedSeconds += card.DurationSeconds;
                }

                AssertTypedDefinition(recipe.Finale);
                Assert.That(recipe.Finale.ScheduledStartSeconds,
                    Is.EqualTo(accumulatedSeconds));
                accumulatedSeconds += recipe.Finale.DurationSeconds;
                Assert.That(recipe.PredictedDurationSeconds,
                    Is.EqualTo(accumulatedSeconds));
                Assert.That(accumulatedSeconds, Is.InRange(70, 90));
                progress.BeginChallenge();
                progress.RecordResult(RunOutcome.Fail);
                Assert.That(recipe.Difficulty, Is.EqualTo(immutableDifficulty));
                Assert.That(recipe.ToDeterministicSummary(),
                    Is.EqualTo(immutableSummary));
            }

            Assert.That(uniqueInputTuples.Count, Is.EqualTo(256));
            Assert.That(uniqueRecipeSeeds.Count, Is.EqualTo(256));
        }

        [Test]
        public void ContentCatalog_UnknownIdFailsInsteadOfGuessingDefinition()
        {
            Assert.Throws<System.ArgumentException>(() =>
                RunContentCatalog.Get(
                    RunEventKind.EnemyEncounter,
                    "unknown_enemy"));
        }

        [Test]
        public void ContentCatalog_IsOnlyPublicCardFactory_AndCoversFoundation()
        {
            Assert.That(typeof(RunEventCard).GetConstructors(), Is.Empty);

            var catalog = ContentPoolCatalog.CreateFoundationDefault();
            foreach (var entry in catalog.Entries)
            {
                if (entry.Kind == RunEventKind.RopeBuff)
                {
                    continue;
                }

                var definition = RunContentCatalog.Get(entry.Kind, entry.Id);
                Assert.That(definition.ContentId, Is.EqualTo(entry.Id));
                Assert.That(definition.Kind, Is.EqualTo(entry.Kind));
                Assert.That(definition.DurationSeconds,
                    Is.EqualTo(entry.DurationSeconds));
            }
        }

        private static RunOutcome[] BuildRecentSample(int attempts, int clears)
        {
            if (attempts == 0)
            {
                return new RunOutcome[0];
            }

            if (clears == 0)
            {
                return new[]
                {
                    RunOutcome.Fail,
                    RunOutcome.Fail,
                    RunOutcome.Fail,
                    RunOutcome.Fail,
                    RunOutcome.Fail
                };
            }

            if (clears == attempts)
            {
                return new[]
                {
                    RunOutcome.Win,
                    RunOutcome.Win,
                    RunOutcome.Win,
                    RunOutcome.Win,
                    RunOutcome.Win
                };
            }

            return new[]
            {
                RunOutcome.Fail,
                RunOutcome.Win,
                RunOutcome.Fail,
                RunOutcome.Win,
                RunOutcome.Fail
            };
        }

        private static void AssertRopeChoicesAreLegal(
            IReadOnlyList<RopeBuffChoice> choices)
        {
            for (var index = 0; index < choices.Count; index++)
            {
                Assert.That(choices[index].LeftBuffId, Is.Not.EqualTo(choices[index].RightBuffId));
                if (index < 2)
                {
                    continue;
                }

                Assert.That(
                    choices[index].LeftBuffId == choices[index - 1].LeftBuffId &&
                    choices[index - 1].LeftBuffId == choices[index - 2].LeftBuffId,
                    Is.False);
                Assert.That(
                    choices[index].RightBuffId == choices[index - 1].RightBuffId &&
                    choices[index - 1].RightBuffId == choices[index - 2].RightBuffId,
                    Is.False);
            }
        }

        private static void AssertTypedDefinition(RunEventCard card)
        {
            Assert.That(card.HitPoints, Is.GreaterThan(0), card.ContentId);
            Assert.That(card.Speed, Is.GreaterThan(0d), card.ContentId);
            Assert.That(card.RowCount, Is.GreaterThan(0), card.ContentId);
            Assert.That(card.RewardOrEffectId, Is.Not.Null.And.Not.Empty,
                card.ContentId);
            Assert.That(card.DurationSeconds, Is.GreaterThan(0), card.ContentId);
        }
    }
}
