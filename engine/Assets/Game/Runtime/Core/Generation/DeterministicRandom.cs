using System;

namespace GuardBridge.Core.Generation
{
    public sealed class DeterministicRandom
    {
        private const uint NonZeroFallbackSeed = 0x6D2B79F5u;
        private uint _state;

        public DeterministicRandom(int seed)
        {
            _state = unchecked((uint)seed);
            if (_state == 0u)
            {
                _state = NonZeroFallbackSeed;
            }
        }

        public uint NextUInt()
        {
            var value = _state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            _state = value;
            return value;
        }

        public int NextInt(int minimumInclusive, int maximumExclusive)
        {
            if (maximumExclusive <= minimumInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumExclusive));
            }

            var range = unchecked((uint)(maximumExclusive - minimumInclusive));
            return minimumInclusive + (int)(NextUInt() % range);
        }

        public double NextUnit()
        {
            return (NextUInt() & 0x00FFFFFFu) / 16777216.0d;
        }
    }
}
