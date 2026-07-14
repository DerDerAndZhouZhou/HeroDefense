using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Approach
{
    public sealed class OpeningApproachConfig
    {
        private readonly List<double> _choiceProgresses;

        public OpeningApproachConfig(
            double durationSeconds,
            IEnumerable<double> choiceProgresses)
        {
            if (!IsFinite(durationSeconds) || durationSeconds <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            if (choiceProgresses == null)
            {
                throw new ArgumentNullException(nameof(choiceProgresses));
            }

            _choiceProgresses = new List<double>(choiceProgresses);
            if (_choiceProgresses.Count != 3)
            {
                throw new ArgumentException(
                    "The opening approach requires exactly three choice thresholds.",
                    nameof(choiceProgresses));
            }

            var previous = 0d;
            for (var index = 0; index < _choiceProgresses.Count; index++)
            {
                var current = _choiceProgresses[index];
                if (!IsFinite(current) || current <= previous || current >= 1d)
                {
                    throw new ArgumentException(
                        "Choice thresholds must be strictly increasing inside (0, 1).",
                        nameof(choiceProgresses));
                }

                previous = current;
            }

            DurationSeconds = durationSeconds;
        }

        public double DurationSeconds { get; }

        public IReadOnlyList<double> ChoiceProgresses => _choiceProgresses;

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}

