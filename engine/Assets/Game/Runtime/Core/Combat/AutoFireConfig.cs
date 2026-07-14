using System;

namespace GuardBridge.Core.Combat
{
    public sealed class AutoFireConfig
    {
        public AutoFireConfig(
            double fireRate,
            int projectileCount,
            double columnSpacing,
            double spawnProgress,
            double projectileSpeed,
            int damage)
        {
            if (!IsFinite(fireRate) || fireRate <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(fireRate));
            }

            if (projectileCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(projectileCount));
            }

            if (!IsFinite(columnSpacing) || columnSpacing < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(columnSpacing));
            }

            if (!IsFinite(spawnProgress) || spawnProgress < 0d || spawnProgress >= 1d)
            {
                throw new ArgumentOutOfRangeException(nameof(spawnProgress));
            }

            if (!IsFinite(projectileSpeed) || projectileSpeed <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(projectileSpeed));
            }

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            FireRate = fireRate;
            ProjectileCount = projectileCount;
            ColumnSpacing = columnSpacing;
            SpawnProgress = spawnProgress;
            ProjectileSpeed = projectileSpeed;
            Damage = damage;
        }

        public double FireRate { get; }

        public int ProjectileCount { get; }

        public double ColumnSpacing { get; }

        public double SpawnProgress { get; }

        public double ProjectileSpeed { get; }

        public int Damage { get; }

        public double FireInterval => 1d / FireRate;

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}

