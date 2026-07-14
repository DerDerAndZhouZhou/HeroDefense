using System;

namespace GuardBridge.Core.Progress
{
    public sealed class RunProgressService
    {
        private readonly IProgressRepository _repository;

        public RunProgressService(IProgressRepository repository)
        {
            _repository = repository ??
                throw new ArgumentNullException(nameof(repository));
        }

        public void Begin(string sessionId)
        {
            ValidateSessionId(sessionId);
            var progress = LoadProgress();
            if (progress.HasBegunSession(sessionId))
            {
                return;
            }

            if (_repository.ActiveSessionId != null &&
                !_repository.ActiveSessionResolved)
            {
                return;
            }

            if (!progress.TryBeginChallenge(sessionId))
            {
                return;
            }

            _repository.Save(progress, sessionId, false);
        }

        public void Complete(string sessionId)
        {
            Resolve(sessionId, RunOutcome.Win);
        }

        public void Fail(string sessionId)
        {
            Resolve(sessionId, RunOutcome.Fail);
        }

        private void Resolve(string sessionId, RunOutcome outcome)
        {
            ValidateSessionId(sessionId);
            var progress = LoadProgress();
            if (!progress.HasBegunSession(sessionId) ||
                !IsActiveSession(sessionId) ||
                _repository.ActiveSessionResolved)
            {
                return;
            }

            progress.RecordResult(outcome);
            _repository.Save(progress, sessionId, true);
        }

        private PlayerProgress LoadProgress()
        {
            var progress = _repository.Load();
            if (progress == null)
            {
                throw new InvalidOperationException(
                    "The progress repository returned null.");
            }

            return progress;
        }

        private bool IsActiveSession(string sessionId)
        {
            return string.Equals(
                _repository.ActiveSessionId,
                sessionId,
                StringComparison.Ordinal);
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
    }
}
