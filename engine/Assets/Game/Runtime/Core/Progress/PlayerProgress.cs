using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GuardBridge.Core.Progress
{
    public sealed class PlayerProgress
    {
        public const int CurrentSaveVersion = 1;
        public const int RecentCapacity = 5;

        private readonly List<RunOutcome> _recentResults;
        private readonly ReadOnlyCollection<RunOutcome> _readOnlyRecentResults;
        private readonly List<string> _begunSessionIds;
        private readonly HashSet<string> _begunSessionIdSet;
        private readonly ReadOnlyCollection<string> _readOnlyBegunSessionIds;

        public PlayerProgress(
            int challengeCount = 0,
            int clearCount = 0,
            IEnumerable<RunOutcome> recentResults = null,
            int saveVersion = CurrentSaveVersion,
            IEnumerable<string> begunSessionIds = null)
        {
            if (challengeCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(challengeCount));
            }

            if (clearCount < 0 || clearCount > challengeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(clearCount));
            }

            if (saveVersion <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(saveVersion));
            }

            ChallengeCount = challengeCount;
            ClearCount = clearCount;
            SaveVersion = saveVersion;
            _recentResults = new List<RunOutcome>(RecentCapacity);
            _readOnlyRecentResults = _recentResults.AsReadOnly();
            _begunSessionIds = new List<string>();
            _begunSessionIdSet = new HashSet<string>(StringComparer.Ordinal);
            _readOnlyBegunSessionIds = _begunSessionIds.AsReadOnly();

            if (recentResults != null)
            {
                foreach (var outcome in recentResults)
                {
                    ValidateOutcome(outcome);
                    _recentResults.Add(outcome);
                    TrimRecentResults();
                }
            }

            if (begunSessionIds == null)
            {
                return;
            }

            foreach (var sessionId in begunSessionIds)
            {
                ValidateSessionId(sessionId);
                if (!_begunSessionIdSet.Add(sessionId))
                {
                    throw new ArgumentException(
                        "Begun session ids must be unique.",
                        nameof(begunSessionIds));
                }

                _begunSessionIds.Add(sessionId);
            }
        }

        public int ChallengeCount { get; private set; }

        public int ClearCount { get; private set; }

        public int FailureCount => ChallengeCount - ClearCount;

        public int SaveVersion { get; }

        public IReadOnlyList<RunOutcome> RecentResults => _readOnlyRecentResults;

        public IReadOnlyList<string> BegunSessionIds =>
            _readOnlyBegunSessionIds;

        public int RecentWinCount
        {
            get
            {
                var wins = 0;
                for (var index = 0; index < _recentResults.Count; index++)
                {
                    if (_recentResults[index] == RunOutcome.Win)
                    {
                        wins++;
                    }
                }

                return wins;
            }
        }

        public void BeginChallenge()
        {
            ChallengeCount = checked(ChallengeCount + 1);
        }

        public bool TryBeginChallenge(string sessionId)
        {
            ValidateSessionId(sessionId);
            if (!_begunSessionIdSet.Add(sessionId))
            {
                return false;
            }

            try
            {
                ChallengeCount = checked(ChallengeCount + 1);
            }
            catch
            {
                _begunSessionIdSet.Remove(sessionId);
                throw;
            }

            _begunSessionIds.Add(sessionId);
            return true;
        }

        public bool HasBegunSession(string sessionId)
        {
            ValidateSessionId(sessionId);
            return _begunSessionIdSet.Contains(sessionId);
        }

        public void RecordResult(RunOutcome outcome)
        {
            ValidateOutcome(outcome);

            if (outcome == RunOutcome.Win)
            {
                if (ClearCount >= ChallengeCount)
                {
                    throw new InvalidOperationException("A win requires an unfinished challenge.");
                }

                ClearCount = checked(ClearCount + 1);
            }

            _recentResults.Add(outcome);
            TrimRecentResults();
        }

        private static void ValidateOutcome(RunOutcome outcome)
        {
            if (outcome != RunOutcome.Fail && outcome != RunOutcome.Win)
            {
                throw new ArgumentOutOfRangeException(nameof(outcome));
            }
        }

        private static void ValidateSessionId(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                throw new ArgumentException(
                    "A session id is required.",
                    nameof(sessionId));
            }
        }

        private void TrimRecentResults()
        {
            while (_recentResults.Count > RecentCapacity)
            {
                _recentResults.RemoveAt(0);
            }
        }
    }
}
