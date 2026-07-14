using System;
using System.Collections;
using GuardBridge.Core.Progress;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GuardBridge.Runtime.Tests
{
    public sealed class ProgressPersistencePlayModeTests
    {
        private string prefix;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            prefix = "guardbridge.task5." + Guid.NewGuid().ToString("N");
            DeletePrefixKeys();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DeletePrefixKeys();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BeginReloadCompleteReload_PersistsExactlyOneWin()
        {
            var firstRepository = new PlayerPrefsProgressRepository(prefix);
            new RunProgressService(firstRepository).Begin("session-1");

            yield return null;
            var afterBegin = new PlayerPrefsProgressRepository(prefix);
            var begunProgress = afterBegin.Load();
            Assert.That(begunProgress.ChallengeCount, Is.EqualTo(1));
            Assert.That(begunProgress.ClearCount, Is.Zero);
            Assert.That(afterBegin.ActiveSessionId, Is.EqualTo("session-1"));
            Assert.That(afterBegin.ActiveSessionResolved, Is.False);

            new RunProgressService(afterBegin).Complete("session-1");

            yield return null;
            var afterComplete = new PlayerPrefsProgressRepository(prefix);
            var completedProgress = afterComplete.Load();
            Assert.That(completedProgress.ChallengeCount, Is.EqualTo(1));
            Assert.That(completedProgress.ClearCount, Is.EqualTo(1));
            Assert.That(completedProgress.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Win }));
            Assert.That(afterComplete.ActiveSessionId, Is.EqualTo("session-1"));
            Assert.That(afterComplete.ActiveSessionResolved, Is.True);
        }

        [Test]
        public void RepositoryRoundTrip_PreservesVersionCountsAndLatestFive()
        {
            var expectedOutcomes = new[]
            {
                RunOutcome.Fail,
                RunOutcome.Win,
                RunOutcome.Fail,
                RunOutcome.Win,
                RunOutcome.Win
            };
            var repository = new PlayerPrefsProgressRepository(prefix);
            repository.Save(
                new PlayerProgress(
                    7,
                    3,
                    expectedOutcomes,
                    2,
                    new[] { "versioned-session" }),
                "versioned-session",
                true);

            var reloadedRepository = new PlayerPrefsProgressRepository(prefix);
            var actual = reloadedRepository.Load();

            Assert.That(actual.SaveVersion, Is.EqualTo(2));
            Assert.That(actual.ChallengeCount, Is.EqualTo(7));
            Assert.That(actual.ClearCount, Is.EqualTo(3));
            Assert.That(actual.RecentResults, Is.EqualTo(expectedOutcomes));
            Assert.That(reloadedRepository.ActiveSessionId,
                Is.EqualTo("versioned-session"));
            Assert.That(reloadedRepository.ActiveSessionResolved, Is.True);
        }

        [Test]
        public void Load_ValidTemporaryOverridesOldPrimary_AndPromotesIt()
        {
            var oldRepository = new PlayerPrefsProgressRepository(prefix);
            oldRepository.Save(
                new PlayerProgress(
                    1,
                    1,
                    new[] { RunOutcome.Win },
                    begunSessionIds: new[] { "A" }),
                "A",
                true);

            var stagingPrefix = prefix + ".stage";
            var stagingRepository = new PlayerPrefsProgressRepository(stagingPrefix);
            stagingRepository.Save(
                new PlayerProgress(
                    2,
                    1,
                    new[] { RunOutcome.Win },
                    begunSessionIds: new[] { "A", "B" }),
                "B",
                false);
            CopyRecord(stagingPrefix + ".primary", prefix + ".temporary");
            PlayerPrefs.Save();

            var recoveredRepository = new PlayerPrefsProgressRepository(prefix);
            var recovered = recoveredRepository.Load();

            Assert.That(recovered.ChallengeCount, Is.EqualTo(2));
            Assert.That(recovered.BegunSessionIds,
                Is.EqualTo(new[] { "A", "B" }));
            Assert.That(recoveredRepository.ActiveSessionId, Is.EqualTo("B"));
            Assert.That(recoveredRepository.ActiveSessionResolved, Is.False);
            Assert.That(PlayerPrefs.HasKey(prefix + ".temporary"), Is.False);
            Assert.That(
                PlayerPrefs.GetString(prefix + ".primary"),
                Is.EqualTo(PlayerPrefs.GetString(stagingPrefix + ".primary")));

            var promotedRepository = new PlayerPrefsProgressRepository(prefix);
            Assert.That(promotedRepository.Load().ChallengeCount, Is.EqualTo(2));
            Assert.That(promotedRepository.ActiveSessionId, Is.EqualTo("B"));
        }

        [Test]
        public void Load_InvalidHalfWrittenTemporaryFallsBackToValidPrimary()
        {
            var repository = new PlayerPrefsProgressRepository(prefix);
            repository.Save(
                new PlayerProgress(
                    1,
                    1,
                    new[] { RunOutcome.Win },
                    begunSessionIds: new[] { "A" }),
                "A",
                true);
            PlayerPrefs.SetString(prefix + ".temporary", "half-written");
            PlayerPrefs.SetInt(prefix + ".temporary.version", 1);
            PlayerPrefs.Save();

            var reloadedRepository = new PlayerPrefsProgressRepository(prefix);
            var reloaded = reloadedRepository.Load();

            Assert.That(reloaded.ChallengeCount, Is.EqualTo(1));
            Assert.That(reloaded.ClearCount, Is.EqualTo(1));
            Assert.That(reloaded.BegunSessionIds, Is.EqualTo(new[] { "A" }));
            Assert.That(reloadedRepository.ActiveSessionId, Is.EqualTo("A"));
            Assert.That(reloadedRepository.ActiveSessionResolved, Is.True);
        }

        [UnityTest]
        public IEnumerator InterleavedSessionsRemainIdempotentAcrossReloads()
        {
            new RunProgressService(new PlayerPrefsProgressRepository(prefix))
                .Begin("A");

            yield return null;
            new RunProgressService(new PlayerPrefsProgressRepository(prefix))
                .Begin("B");
            var unresolvedReload = new PlayerPrefsProgressRepository(prefix);
            Assert.That(unresolvedReload.Load().ChallengeCount, Is.EqualTo(1));
            Assert.That(unresolvedReload.ActiveSessionId, Is.EqualTo("A"));

            new RunProgressService(unresolvedReload).Complete("A");
            new RunProgressService(new PlayerPrefsProgressRepository(prefix))
                .Begin("B");

            yield return null;
            var staleReplayRepository = new PlayerPrefsProgressRepository(prefix);
            var staleReplayService = new RunProgressService(staleReplayRepository);
            staleReplayService.Begin("A");
            staleReplayService.Complete("A");
            staleReplayService.Fail("A");
            var finalRepository = new PlayerPrefsProgressRepository(prefix);
            var final = finalRepository.Load();

            Assert.That(final.ChallengeCount, Is.EqualTo(2));
            Assert.That(final.ClearCount, Is.EqualTo(1));
            Assert.That(final.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Win }));
            Assert.That(final.BegunSessionIds,
                Is.EqualTo(new[] { "A", "B" }));
            Assert.That(finalRepository.ActiveSessionId, Is.EqualTo("B"));
            Assert.That(finalRepository.ActiveSessionResolved, Is.False);
        }

        private static void CopyRecord(string sourceBaseKey, string targetBaseKey)
        {
            PlayerPrefs.SetString(
                targetBaseKey,
                PlayerPrefs.GetString(sourceBaseKey));
            PlayerPrefs.SetString(
                targetBaseKey + ".checksum",
                PlayerPrefs.GetString(sourceBaseKey + ".checksum"));
            PlayerPrefs.SetInt(
                targetBaseKey + ".version",
                PlayerPrefs.GetInt(sourceBaseKey + ".version"));
        }

        private void DeletePrefixKeys()
        {
            var suffixes = new[]
            {
                ".primary",
                ".primary.checksum",
                ".primary.version",
                ".temporary",
                ".temporary.checksum",
                ".temporary.version",
                ".stage.primary",
                ".stage.primary.checksum",
                ".stage.primary.version",
                ".stage.temporary",
                ".stage.temporary.checksum",
                ".stage.temporary.version"
            };
            for (var index = 0; index < suffixes.Length; index++)
            {
                PlayerPrefs.DeleteKey(prefix + suffixes[index]);
            }

            PlayerPrefs.Save();
        }
    }
}
