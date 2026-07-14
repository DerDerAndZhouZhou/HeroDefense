using System;
using System.Linq;
using GuardBridge.Core.Difficulty;
using GuardBridge.Core.Progress;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class ProgressAndDifficultyTests
    {
        [Test]
        public void PlayerProgress_KeepsOnlyLatestFiveResults()
        {
            var progress = new PlayerProgress();
            for (var i = 0; i < 6; i++)
            {
                progress.BeginChallenge();
            }

            progress.RecordResult(RunOutcome.Win);
            progress.RecordResult(RunOutcome.Fail);
            progress.RecordResult(RunOutcome.Fail);
            progress.RecordResult(RunOutcome.Win);
            progress.RecordResult(RunOutcome.Fail);
            progress.RecordResult(RunOutcome.Win);

            CollectionAssert.AreEqual(
                new[]
                {
                    RunOutcome.Fail,
                    RunOutcome.Fail,
                    RunOutcome.Win,
                    RunOutcome.Fail,
                    RunOutcome.Win
                },
                progress.RecentResults);
            Assert.That(progress.ChallengeCount, Is.EqualTo(6));
            Assert.That(progress.ClearCount, Is.EqualTo(3));
            Assert.That(progress.RecentWinCount, Is.EqualTo(2));
            Assert.That(progress.FailureCount, Is.EqualTo(3));
        }

        [Test]
        public void PlayerProgress_CopiesInputHistoryAndValidatesCounts()
        {
            var history = new[] { RunOutcome.Fail, RunOutcome.Win };
            var progress = new PlayerProgress(4, 1, history, 2);
            history[0] = RunOutcome.Win;

            CollectionAssert.AreEqual(
                new[] { RunOutcome.Fail, RunOutcome.Win },
                progress.RecentResults);
            Assert.That(progress.SaveVersion, Is.EqualTo(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerProgress(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerProgress(1, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerProgress(1, 0, saveVersion: 0));
        }

        [TestCase(0, 0, "", 0.98d)]
        [TestCase(20, 0, "FFFFF", 0.85d)]
        [TestCase(400, 400, "WWWWW", 2.20d)]
        public void DifficultyDirector_MatchesApprovedFormula(
            int attempts,
            int clears,
            string recent,
            double expected)
        {
            var outcomes = recent.Select(character =>
                character == 'W' ? RunOutcome.Win : RunOutcome.Fail);
            var progress = new PlayerProgress(attempts, clears, outcomes);

            Assert.That(
                DifficultyDirector.Calculate(progress),
                Is.EqualTo(expected).Within(0.000001d));
        }
    }
}
