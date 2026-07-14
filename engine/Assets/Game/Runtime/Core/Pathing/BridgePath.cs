using System;

namespace GuardBridge.Core.Pathing
{
    public enum BridgeSegment
    {
        SharedApproach = 0,
        LeftBranch = 1,
        RightBranch = 2
    }

    public readonly struct Direction2
    {
        public Direction2(double x, double y)
        {
            X = x;
            Y = y;
        }

        public double X { get; }

        public double Y { get; }
    }

    public sealed class BridgePath
    {
        private static readonly Direction2 Forward = new Direction2(0.0d, 1.0d);

        public BridgePath(
            double splitProgress,
            double leftBranchX,
            double rightBranchX)
        {
            if (!IsFinite(splitProgress) || splitProgress <= 0.0d || splitProgress >= 1.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(splitProgress));
            }

            if (!IsFinite(leftBranchX))
            {
                throw new ArgumentOutOfRangeException(nameof(leftBranchX));
            }

            if (!IsFinite(rightBranchX))
            {
                throw new ArgumentOutOfRangeException(nameof(rightBranchX));
            }

            if (leftBranchX >= rightBranchX)
            {
                throw new ArgumentException("The left branch must be left of the right branch.");
            }

            SplitProgress = splitProgress;
            LeftBranchX = leftBranchX;
            RightBranchX = rightBranchX;
        }

        public double SplitProgress { get; }

        public double LeftBranchX { get; }

        public double RightBranchX { get; }

        public Direction2 ForwardShotDirection => Forward;

        public BridgeSegment ResolveProjectileSegment(double progress, double projectileX)
        {
            ValidateProgress(progress);
            if (!IsFinite(projectileX))
            {
                throw new ArgumentOutOfRangeException(nameof(projectileX));
            }

            if (progress < SplitProgress)
            {
                return BridgeSegment.SharedApproach;
            }

            return projectileX < 0.0d
                ? BridgeSegment.LeftBranch
                : BridgeSegment.RightBranch;
        }

        public double ResolveEnemyTargetX(double progress, double playerX)
        {
            ValidateProgress(progress);
            if (!IsFinite(playerX))
            {
                throw new ArgumentOutOfRangeException(nameof(playerX));
            }

            return progress > SplitProgress ? RightBranchX : playerX;
        }

        private static void ValidateProgress(double progress)
        {
            if (!IsFinite(progress) || progress < 0.0d || progress > 1.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(progress));
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
