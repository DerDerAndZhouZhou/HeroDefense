using System;
using System.Text;

namespace GuardBridge.Core.Generation
{
    public static class DeterministicSeed
    {
        private const uint FnvOffsetBasis = 2166136261u;
        private const uint FnvPrime = 16777619u;

        public static int From(string saveId, int challengeCount, string buildVersion)
        {
            if (string.IsNullOrWhiteSpace(saveId))
            {
                throw new ArgumentException("A save id is required.", nameof(saveId));
            }

            if (challengeCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(challengeCount));
            }

            if (string.IsNullOrWhiteSpace(buildVersion))
            {
                throw new ArgumentException("A build version is required.", nameof(buildVersion));
            }

            var bytes = Encoding.UTF8.GetBytes(
                saveId + "|" + challengeCount + "|" + buildVersion);
            var hash = FnvOffsetBasis;
            for (var index = 0; index < bytes.Length; index++)
            {
                hash ^= bytes[index];
                hash = unchecked(hash * FnvPrime);
            }

            return unchecked((int)hash);
        }
    }
}
