using System;
using System.Collections.Generic;
using GuardBridge.Core.Generation;

namespace GuardBridge.Core.Combat
{
    public static class ShanhaijingWaveFactory
    {
        private static readonly string[] Archetypes =
        {
            "stone_shell",
            "feather_ear",
            "moss_horn",
            "wind_fang"
        };

        public static IReadOnlyList<EnemySpawnSpec> CreateRow(
            string rowId,
            double startProgress,
            int maximumHealth,
            int seed)
        {
            if (string.IsNullOrWhiteSpace(rowId))
            {
                throw new ArgumentException("A row id is required.", nameof(rowId));
            }

            if (startProgress <= 0d || startProgress > 1d ||
                double.IsNaN(startProgress) || double.IsInfinity(startProgress))
            {
                throw new ArgumentOutOfRangeException(nameof(startProgress));
            }

            if (maximumHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            }

            var random = new DeterministicRandom(seed);
            var assignments = new string[8];
            for (var index = 0; index < assignments.Length; index++)
            {
                assignments[index] = index < Archetypes.Length
                    ? Archetypes[index]
                    : Archetypes[random.NextInt(0, Archetypes.Length)];
            }

            for (var index = assignments.Length - 1; index > 0; index--)
            {
                var other = random.NextInt(0, index + 1);
                var temporary = assignments[index];
                assignments[index] = assignments[other];
                assignments[other] = temporary;
            }

            var row = new List<EnemySpawnSpec>(8);
            for (var index = 0; index < 8; index++)
            {
                row.Add(new EnemySpawnSpec(
                    rowId + "-" + index,
                    0.12d + (index * 0.10d),
                    startProgress,
                    0.10d,
                    0.35d,
                    maximumHealth,
                    assignments[index]));
            }

            return row.AsReadOnly();
        }
    }
}

