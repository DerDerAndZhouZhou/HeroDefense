using System.Collections.Generic;

namespace GuardBridge.Core.Generation
{
    public static class RewardValuePool
    {
        private static readonly int[] Values =
        {
            300000,
            165000,
            150000,
            98892
        };

        public static IReadOnlyList<int> ApprovedValues => Values;

        public static IReadOnlyList<int> DrawThree(int seed)
        {
            var shuffled = (int[])Values.Clone();
            var random = new DeterministicRandom(seed);
            for (var index = shuffled.Length - 1; index > 0; index--)
            {
                var other = random.NextInt(0, index + 1);
                var temporary = shuffled[index];
                shuffled[index] = shuffled[other];
                shuffled[other] = temporary;
            }

            return new[] { shuffled[0], shuffled[1], shuffled[2] };
        }
    }
}
