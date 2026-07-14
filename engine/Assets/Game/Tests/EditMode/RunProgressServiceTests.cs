using GuardBridge.Core.Progress;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class RunProgressServiceTests
    {
        [Test]
        public void BeginAndComplete_DuplicateCallbacksPersistExactlyOnce()
        {
            var repository = new RecordingProgressRepository();
            var service = new RunProgressService(repository);

            service.Begin("session-1");
            service.Begin("session-1");
            service.Complete("session-1");
            service.Complete("session-1");

            Assert.That(repository.Progress.ChallengeCount, Is.EqualTo(1));
            Assert.That(repository.Progress.ClearCount, Is.EqualTo(1));
            Assert.That(repository.Progress.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Win }));
            Assert.That(repository.SaveCount, Is.EqualTo(2));
            Assert.That(repository.LoadCount, Is.EqualTo(4));
            Assert.That(repository.ActiveSessionId, Is.EqualTo("session-1"));
            Assert.That(repository.ActiveSessionResolved, Is.True);
        }

        [Test]
        public void Fail_DuplicateAndLateCallbacksDoNotMutateResolvedSession()
        {
            var repository = new RecordingProgressRepository();
            var service = new RunProgressService(repository);

            service.Begin("session-fail");
            service.Fail("session-fail");
            service.Fail("session-fail");
            service.Complete("session-fail");

            Assert.That(repository.Progress.ChallengeCount, Is.EqualTo(1));
            Assert.That(repository.Progress.ClearCount, Is.Zero);
            Assert.That(repository.Progress.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Fail }));
            Assert.That(repository.SaveCount, Is.EqualTo(2));
            Assert.That(repository.LoadCount, Is.EqualTo(4));
        }

        [Test]
        public void CompleteAndFail_UnknownSessionReturnWithoutSaving()
        {
            var repository = new RecordingProgressRepository();
            var service = new RunProgressService(repository);

            service.Complete("unknown");
            service.Fail("unknown");

            Assert.That(repository.Progress.ChallengeCount, Is.Zero);
            Assert.That(repository.SaveCount, Is.Zero);
            Assert.That(repository.LoadCount, Is.EqualTo(2));
        }

        [Test]
        public void ResolvedAThenB_ReplayedACallbacksNeverMutateAgain()
        {
            var repository = new RecordingProgressRepository();
            var service = new RunProgressService(repository);

            service.Begin("A");
            service.Complete("A");
            service.Begin("B");
            var saveCountBeforeReplay = repository.SaveCount;

            service.Begin("A");
            service.Complete("A");
            service.Fail("A");

            Assert.That(repository.Progress.ChallengeCount, Is.EqualTo(2));
            Assert.That(repository.Progress.ClearCount, Is.EqualTo(1));
            Assert.That(repository.Progress.RecentResults,
                Is.EqualTo(new[] { RunOutcome.Win }));
            Assert.That(repository.Progress.BegunSessionIds,
                Is.EqualTo(new[] { "A", "B" }));
            Assert.That(repository.ActiveSessionId, Is.EqualTo("B"));
            Assert.That(repository.ActiveSessionResolved, Is.False);
            Assert.That(repository.SaveCount, Is.EqualTo(saveCountBeforeReplay));
        }

        [Test]
        public void BeginBWhileAUnresolved_IsRejectedUntilAResolves()
        {
            var repository = new RecordingProgressRepository();

            new RunProgressService(repository).Begin("A");
            new RunProgressService(repository).Begin("B");

            Assert.That(repository.Progress.ChallengeCount, Is.EqualTo(1));
            Assert.That(repository.Progress.BegunSessionIds,
                Is.EqualTo(new[] { "A" }));
            Assert.That(repository.ActiveSessionId, Is.EqualTo("A"));
            Assert.That(repository.ActiveSessionResolved, Is.False);
            Assert.That(repository.SaveCount, Is.EqualTo(1));

            new RunProgressService(repository).Complete("A");
            new RunProgressService(repository).Begin("B");

            Assert.That(repository.Progress.ChallengeCount, Is.EqualTo(2));
            Assert.That(repository.Progress.BegunSessionIds,
                Is.EqualTo(new[] { "A", "B" }));
            Assert.That(repository.ActiveSessionId, Is.EqualTo("B"));
        }

        private sealed class RecordingProgressRepository : IProgressRepository
        {
            public PlayerProgress Progress { get; private set; } =
                new PlayerProgress();

            public string ActiveSessionId { get; private set; }

            public bool ActiveSessionResolved { get; private set; }

            public int LoadCount { get; private set; }

            public int SaveCount { get; private set; }

            public PlayerProgress Load()
            {
                LoadCount++;
                return Progress;
            }

            public void Save(
                PlayerProgress progress,
                string activeSessionId,
                bool resolved)
            {
                Progress = progress;
                ActiveSessionId = activeSessionId;
                ActiveSessionResolved = resolved;
                SaveCount++;
            }
        }
    }
}
