using System;

namespace GuardBridge.Core.Combat
{
    public sealed class PlayerLateralConfig
    {
        public PlayerLateralConfig(double leftX, double rightX, double moveSpeed)
        {
            if (!IsFinite(leftX))
            {
                throw new ArgumentOutOfRangeException(nameof(leftX));
            }

            if (!IsFinite(rightX))
            {
                throw new ArgumentOutOfRangeException(nameof(rightX));
            }

            if (leftX >= rightX)
            {
                throw new ArgumentException("The left target must be left of the right target.");
            }

            if (!IsFinite(moveSpeed) || moveSpeed <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(moveSpeed));
            }

            LeftX = leftX;
            RightX = rightX;
            MoveSpeed = moveSpeed;
        }

        public double LeftX { get; }

        public double RightX { get; }

        public double MoveSpeed { get; }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}

