using System;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Difficulty
{
    public static class DifficultyDirector
    {
        public static double Calculate(PlayerProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var attempts = progress.ChallengeCount;
            var clears = progress.ClearCount;
            var recentCount = progress.RecentResults.Count;
            var recentWins = progress.RecentWinCount;

            var baseScale = Math.Min(2.0d, 1.0d + 0.08d * Math.Sqrt(clears));
            var historyRate = (clears + 2.0d) / (attempts + 4.0d);
            var historyAdjustment = Clamp(
                (historyRate - 0.55d) * 0.40d,
                -0.10d,
                0.10d);
            var recentRate = (recentWins + 1.0d) / (recentCount + 2.0d);
            var recentAdjustment = recentCount == 0
                ? 0.0d
                : Clamp((recentRate - 0.55d) * 0.35d, -0.12d, 0.08d);

            return Clamp(
                baseScale * (1.0d + historyAdjustment + recentAdjustment),
                0.85d,
                2.20d);
        }

        private static double Clamp(double value, double minimum, double maximum)
        {
            if (value < minimum)
            {
                return minimum;
            }

            return value > maximum ? maximum : value;
        }
    }
}
