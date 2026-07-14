using System;

namespace GuardBridge.Core.Combat
{
    public sealed class BuffGateConfig
    {
        public BuffGateConfig(int initialValue, int maximumValue)
        {
            if (initialValue < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialValue));
            }

            if (maximumValue < initialValue)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumValue));
            }

            InitialValue = initialValue;
            MaximumValue = maximumValue;
        }

        public int InitialValue { get; }

        public int MaximumValue { get; }

        public int HitIncrement => 1;
    }
}
