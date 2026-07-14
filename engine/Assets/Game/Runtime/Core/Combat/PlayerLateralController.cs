using System;
using GuardBridge.Core.Pathing;

namespace GuardBridge.Core.Combat
{
    public enum PlayerSide
    {
        Left = 0,
        Right = 1
    }

    public sealed class PlayerLateralController
    {
        private static readonly Direction2 Forward = new Direction2(0d, 1d);
        private readonly PlayerLateralConfig _config;

        public PlayerLateralController(PlayerLateralConfig config, double startX)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            if (!IsFinite(startX) || startX < config.LeftX || startX > config.RightX)
            {
                throw new ArgumentOutOfRangeException(nameof(startX));
            }

            CurrentX = startX;
            TargetX = startX;
        }

        public double CurrentX { get; private set; }

        public double TargetX { get; private set; }

        public Direction2 ForwardDirection => Forward;

        public void SelectSide(PlayerSide side)
        {
            if (side != PlayerSide.Left && side != PlayerSide.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(side));
            }

            TargetX = side == PlayerSide.Left
                ? _config.LeftX
                : _config.RightX;
        }

        public void Step(double deltaTime)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            CurrentX = MoveTowards(
                CurrentX,
                TargetX,
                _config.MoveSpeed * deltaTime);
        }

        private static double MoveTowards(double current, double target, double maximumDelta)
        {
            var difference = target - current;
            if (Math.Abs(difference) <= maximumDelta)
            {
                return target;
            }

            return current + (Math.Sign(difference) * maximumDelta);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
