using System;
using System.Collections.Generic;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Approach
{
    public enum ApproachLane
    {
        Left = 0,
        Right = 1
    }

    public enum OpeningApproachState
    {
        Ready = 0,
        Travelling = 1,
        BridgeReady = 2
    }

    public sealed class OpeningApproachController
    {
        private const double ProgressEpsilon = 0.000000001d;
        private readonly List<RopeBuffChoice> _choices;
        private readonly OpeningApproachConfig _config;
        private readonly List<string> _collectedBuffIds = new List<string>(3);
        private int _nextChoiceIndex;

        public OpeningApproachController(
            IEnumerable<RopeBuffChoice> choices,
            OpeningApproachConfig config,
            ApproachLane initialLane)
        {
            if (choices == null)
            {
                throw new ArgumentNullException(nameof(choices));
            }

            _config = config ?? throw new ArgumentNullException(nameof(config));
            ValidateLane(initialLane);
            _choices = new List<RopeBuffChoice>(choices);
            if (_choices.Count != 3)
            {
                throw new ArgumentException(
                    "The opening approach requires exactly three buff choices.",
                    nameof(choices));
            }

            for (var index = 0; index < _choices.Count; index++)
            {
                if (_choices[index] == null)
                {
                    throw new ArgumentException(
                        "Buff choices cannot contain null.",
                        nameof(choices));
                }
            }

            CurrentLane = initialLane;
            State = OpeningApproachState.Ready;
        }

        public OpeningApproachState State { get; private set; }

        public ApproachLane CurrentLane { get; private set; }

        public double Progress { get; private set; }

        public IReadOnlyList<string> CollectedBuffIds => _collectedBuffIds;

        public bool CanEnterBridge => State == OpeningApproachState.BridgeReady;

        public void Begin(PlayerProgress playerProgress)
        {
            if (playerProgress == null)
            {
                throw new ArgumentNullException(nameof(playerProgress));
            }

            if (State != OpeningApproachState.Ready)
            {
                throw new InvalidOperationException(
                    "The opening approach can begin only once.");
            }

            playerProgress.BeginChallenge();
            State = OpeningApproachState.Travelling;
        }

        public void SelectLane(ApproachLane lane)
        {
            ValidateLane(lane);
            if (State != OpeningApproachState.Travelling)
            {
                throw new InvalidOperationException(
                    "Lanes can change only while the opening approach is travelling.");
            }

            CurrentLane = lane;
        }

        public IReadOnlyList<string> Step(double deltaTime)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (State != OpeningApproachState.Travelling)
            {
                throw new InvalidOperationException(
                    "The opening approach must be travelling before it can advance.");
            }

            Progress = Math.Min(
                1d,
                Progress + (deltaTime / _config.DurationSeconds));
            var newlyCollected = new List<string>();
            while (_nextChoiceIndex < _choices.Count &&
                   Progress + ProgressEpsilon >=
                   _config.ChoiceProgresses[_nextChoiceIndex])
            {
                var choice = _choices[_nextChoiceIndex];
                var buffId = CurrentLane == ApproachLane.Left
                    ? choice.LeftBuffId
                    : choice.RightBuffId;
                _collectedBuffIds.Add(buffId);
                newlyCollected.Add(buffId);
                _nextChoiceIndex++;
            }

            if (Progress >= 1d)
            {
                State = OpeningApproachState.BridgeReady;
            }

            return newlyCollected;
        }

        private static void ValidateLane(ApproachLane lane)
        {
            if (lane != ApproachLane.Left && lane != ApproachLane.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(lane));
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
