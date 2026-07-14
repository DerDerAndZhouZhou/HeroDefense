using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace GuardBridge.Core.Combat
{
    public sealed class ProjectilePool
    {
        private readonly List<ProjectileState> _items;
        private readonly ReadOnlyCollection<ProjectileState> _readOnlyItems;
        private long _nextId;

        public ProjectilePool(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _items = new List<ProjectileState>(capacity);
            for (var index = 0; index < capacity; index++)
            {
                _items.Add(new ProjectileState());
            }

            _readOnlyItems = _items.AsReadOnly();
        }

        public int Capacity => _items.Count;

        public IReadOnlyList<ProjectileState> Items => _readOnlyItems;

        public int AvailableCount => Capacity - ActiveCount;

        public int ActiveCount
        {
            get
            {
                var count = 0;
                for (var index = 0; index < _items.Count; index++)
                {
                    if (_items[index].IsActive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public ProjectileState Spawn(
            double x,
            double progress,
            double speed,
            int damage)
        {
            if (!IsFinite(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }

            if (!IsFinite(progress) || progress < 0.0d || progress >= 1.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(progress));
            }

            if (!IsFinite(speed) || speed <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(speed));
            }

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            for (var index = 0; index < _items.Count; index++)
            {
                var projectile = _items[index];
                if (projectile.IsActive)
                {
                    continue;
                }

                _nextId = checked(_nextId + 1L);
                projectile.Activate(_nextId, x, progress, speed, damage);
                return projectile;
            }

            return null;
        }

        public ProjectileState Spawn(
            long volleyId,
            int emitterId,
            CombatBranch branch,
            int slotIndex,
            double x,
            double progress,
            double speed,
            int damage,
            int penetration,
            long targetBatchVersion = 0L)
        {
            if (volleyId <= 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(volleyId));
            }

            if (emitterId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(emitterId));
            }

            if (branch != CombatBranch.Left && branch != CombatBranch.Right)
            {
                throw new ArgumentOutOfRangeException(nameof(branch));
            }

            if (slotIndex < 0 || slotIndex >= BranchSlotLayout.RequiredSlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }

            if (!IsFinite(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }

            if (!IsFinite(progress) || progress < 0.0d || progress >= 1.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(progress));
            }

            if (!IsFinite(speed) || speed <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(speed));
            }

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            if (penetration < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(penetration));
            }

            if (targetBatchVersion < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(targetBatchVersion));
            }

            for (var index = 0; index < _items.Count; index++)
            {
                var projectile = _items[index];
                if (projectile.IsActive)
                {
                    continue;
                }

                _nextId = checked(_nextId + 1L);
                projectile.Activate(
                    _nextId,
                    volleyId,
                    emitterId,
                    branch,
                    slotIndex,
                    x,
                    progress,
                    speed,
                    damage,
                    penetration,
                    targetBatchVersion);
                return projectile;
            }

            return null;
        }

        public void StepAll(double deltaTime, double maximumProgress)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (!IsFinite(maximumProgress) || maximumProgress <= 0.0d)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumProgress));
            }

            for (var index = 0; index < _items.Count; index++)
            {
                var projectile = _items[index];
                if (!projectile.IsActive)
                {
                    continue;
                }

                projectile.Advance(deltaTime);
                if (projectile.Progress >= maximumProgress)
                {
                    projectile.Deactivate();
                }
            }
        }

        public void Release(ProjectileState projectile)
        {
            if (projectile == null)
            {
                throw new ArgumentNullException(nameof(projectile));
            }

            if (!_items.Contains(projectile))
            {
                throw new ArgumentException(
                    "The projectile does not belong to this pool.",
                    nameof(projectile));
            }

            projectile.Deactivate();
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
