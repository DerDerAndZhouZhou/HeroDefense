using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Combat
{
    public sealed class AutoFireController
    {
        private const double TimingEpsilon = 0.000000001d;
        private readonly ProjectilePool _pool;
        private AutoFireConfig _config;
        private double _timeUntilNextVolley;

        public AutoFireController(ProjectilePool pool, AutoFireConfig config)
        {
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public AutoFireConfig Config => _config;

        public IReadOnlyList<ProjectileState> Step(double deltaTime, double playerX)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            if (!IsFinite(playerX))
            {
                throw new ArgumentOutOfRangeException(nameof(playerX));
            }

            var spawned = new List<ProjectileState>();
            var remaining = deltaTime;
            while (remaining + TimingEpsilon >= _timeUntilNextVolley)
            {
                remaining = Math.Max(0d, remaining - _timeUntilNextVolley);
                SpawnVolley(playerX, spawned);
                _timeUntilNextVolley = _config.FireInterval;
            }

            _timeUntilNextVolley = Math.Max(0d, _timeUntilNextVolley - remaining);
            return spawned;
        }

        public void UpdateConfig(AutoFireConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _timeUntilNextVolley = Math.Min(
                _timeUntilNextVolley,
                _config.FireInterval);
        }

        private void SpawnVolley(
            double playerX,
            ICollection<ProjectileState> spawned)
        {
            var leftOffset = ((_config.ProjectileCount - 1) * _config.ColumnSpacing) / 2d;
            for (var index = 0; index < _config.ProjectileCount; index++)
            {
                var projectile = _pool.Spawn(
                    playerX - leftOffset + (index * _config.ColumnSpacing),
                    _config.SpawnProgress,
                    _config.ProjectileSpeed,
                    _config.Damage);
                if (projectile != null)
                {
                    spawned.Add(projectile);
                }
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}

