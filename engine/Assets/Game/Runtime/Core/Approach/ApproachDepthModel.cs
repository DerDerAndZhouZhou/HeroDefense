using System;

namespace GuardBridge.Core.Approach
{
    public enum CloudDepthLayer
    {
        Far = 0,
        Middle = 1,
        Near = 2
    }

    public static class ApproachDepthModel
    {
        public static double GetVisualScale(double depth)
        {
            Validate01(depth, nameof(depth));
            var inverse = 1d - depth;
            var eased = 1d - (inverse * inverse * inverse);
            return 0.38d + ((1d - 0.38d) * eased);
        }

        public static double GetValleyFogAlpha(double depth)
        {
            Validate01(depth, nameof(depth));
            if (depth <= 0.55d)
            {
                return 1d;
            }

            if (depth >= 0.90d)
            {
                return 0d;
            }

            return 1d - ((depth - 0.55d) / 0.35d);
        }

        public static double GetCloudOffset(
            CloudDepthLayer layer,
            double elapsedSeconds)
        {
            if (elapsedSeconds < 0d ||
                double.IsNaN(elapsedSeconds) ||
                double.IsInfinity(elapsedSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            }

            double speed;
            switch (layer)
            {
                case CloudDepthLayer.Far:
                    speed = 0.04d;
                    break;
                case CloudDepthLayer.Middle:
                    speed = 0.09d;
                    break;
                case CloudDepthLayer.Near:
                    speed = 0.17d;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(layer));
            }

            return elapsedSeconds * speed;
        }

        private static void Validate01(double value, string parameterName)
        {
            if (value < 0d || value > 1d ||
                double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}

