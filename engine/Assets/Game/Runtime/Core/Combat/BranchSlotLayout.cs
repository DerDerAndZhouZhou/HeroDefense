using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GuardBridge.Core.Combat
{
    public sealed class BranchSlotLayout
    {
        public const int RequiredSlotCount = 8;
        public const double LeftBranchCenter = -0.46d;
        public const double RightBranchCenter = 0.46d;

        private readonly ReadOnlyCollection<double> _coordinates;

        public BranchSlotLayout(IReadOnlyList<double> coordinates)
        {
            if (coordinates == null)
            {
                throw new ArgumentNullException(nameof(coordinates));
            }

            if (coordinates.Count != RequiredSlotCount)
            {
                throw new ArgumentException(
                    "A branch layout must contain exactly eight slots.",
                    nameof(coordinates));
            }

            var copy = new double[coordinates.Count];
            for (var index = 0; index < coordinates.Count; index++)
            {
                var coordinate = coordinates[index];
                if (!IsFinite(coordinate) || coordinate < 0d || coordinate > 1d)
                {
                    throw new ArgumentOutOfRangeException(nameof(coordinates));
                }

                if (index > 0 && coordinate <= copy[index - 1])
                {
                    throw new ArgumentException(
                        "Branch slot coordinates must be strictly increasing.",
                        nameof(coordinates));
                }

                copy[index] = coordinate;
            }

            _coordinates = Array.AsReadOnly(copy);
        }

        public IReadOnlyList<double> Coordinates => _coordinates;

        public static BranchSlotLayout CreateEightSlots()
        {
            return new BranchSlotLayout(new[]
            {
                0.12d,
                0.22d,
                0.32d,
                0.42d,
                0.52d,
                0.62d,
                0.72d,
                0.82d
            });
        }

        public int GetNearestSlotIndex(double coordinate)
        {
            if (!IsFinite(coordinate))
            {
                throw new ArgumentOutOfRangeException(nameof(coordinate));
            }

            var nearestIndex = 0;
            var nearestDistance = Math.Abs(coordinate - _coordinates[0]);
            for (var index = 1; index < _coordinates.Count; index++)
            {
                var distance = Math.Abs(coordinate - _coordinates[index]);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = index;
                }
            }

            return nearestIndex;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
