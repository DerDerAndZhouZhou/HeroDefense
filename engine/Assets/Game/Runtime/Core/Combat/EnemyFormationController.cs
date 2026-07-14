using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Combat
{
    public sealed class EnemyFormationController
    {
        private readonly List<EnemyState> _enemies = new List<EnemyState>();
        private readonly double _splitProgress;

        public EnemyFormationController(double splitProgress)
            : this(splitProgress, 4)
        {
        }

        public EnemyFormationController(double splitProgress, int normalRowSize)
        {
            if (splitProgress <= 0d || splitProgress >= 1d)
            {
                throw new ArgumentOutOfRangeException(nameof(splitProgress));
            }

            if (normalRowSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(normalRowSize));
            }

            _splitProgress = splitProgress;
            NormalRowSize = normalRowSize;
        }

        public IReadOnlyList<EnemyState> Enemies => _enemies;

        public int NormalRowSize { get; }

        public int AliveEnemyCount
        {
            get
            {
                var count = 0;
                for (var index = 0; index < _enemies.Count; index++)
                {
                    if (_enemies[index].IsAlive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public int AliveNormalEnemyCount => CountAliveEnemiesOfKind(EnemyKind.Normal);

        public int AliveBossCount => CountAliveEnemiesOfKind(EnemyKind.Boss);

        public bool HasPlayerContact { get; private set; }

        public string ContactEnemyId { get; private set; }

        public void SpawnNormalRow(IReadOnlyList<EnemySpawnSpec> specs)
        {
            if (specs == null)
            {
                throw new ArgumentNullException(nameof(specs));
            }

            if (specs.Count != NormalRowSize)
            {
                throw new ArgumentException(
                    "A normal enemy row must match the configured row size.",
                    nameof(specs));
            }

            if (HasAliveEnemyOfKind(EnemyKind.Boss))
            {
                throw new InvalidOperationException(
                    "Normal enemies cannot spawn while a boss is alive.");
            }

            ValidateNewSpecs(specs);
            for (var index = 0; index < specs.Count; index++)
            {
                _enemies.Add(new EnemyState(specs[index], EnemyKind.Normal));
            }
        }

        public void SpawnBoss(EnemySpawnSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (AliveEnemyCount != 0)
            {
                throw new InvalidOperationException(
                    "A boss must be the only living enemy in its row.");
            }

            ValidateNewSpecs(new[] { spec });
            _enemies.Add(new EnemyState(spec, EnemyKind.Boss));
        }

        public void Step(double deltaTime, double playerX)
        {
            if (deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            for (var index = 0; index < _enemies.Count; index++)
            {
                var enemy = _enemies[index];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                enemy.Step(deltaTime, _splitProgress, playerX);
                if (!HasPlayerContact && enemy.Progress <= 0d)
                {
                    HasPlayerContact = true;
                    ContactEnemyId = enemy.Id;
                }
            }
        }

        public bool ApplyDamage(string enemyId, int damage)
        {
            if (string.IsNullOrWhiteSpace(enemyId))
            {
                throw new ArgumentException("An enemy id is required.", nameof(enemyId));
            }

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            var enemy = FindEnemy(enemyId);
            if (enemy == null)
            {
                throw new KeyNotFoundException("Unknown enemy id: " + enemyId);
            }

            return enemy.ApplyDamage(damage);
        }

        public EnemyState FindEnemy(string enemyId)
        {
            for (var index = 0; index < _enemies.Count; index++)
            {
                if (string.Equals(_enemies[index].Id, enemyId, StringComparison.Ordinal))
                {
                    return _enemies[index];
                }
            }

            return null;
        }

        private bool HasAliveEnemyOfKind(EnemyKind kind)
        {
            return CountAliveEnemiesOfKind(kind) > 0;
        }

        private int CountAliveEnemiesOfKind(EnemyKind kind)
        {
            var count = 0;
            for (var index = 0; index < _enemies.Count; index++)
            {
                if (_enemies[index].IsAlive && _enemies[index].Kind == kind)
                {
                    count++;
                }
            }

            return count;
        }

        private void ValidateNewSpecs(IReadOnlyList<EnemySpawnSpec> specs)
        {
            var pendingIds = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < specs.Count; index++)
            {
                var spec = specs[index];
                if (spec == null)
                {
                    throw new ArgumentException(
                        "Enemy rows cannot contain null.",
                        nameof(specs));
                }

                if (!pendingIds.Add(spec.Id) || FindEnemy(spec.Id) != null)
                {
                    throw new ArgumentException(
                        "Enemy ids must be unique: " + spec.Id,
                        nameof(specs));
                }
            }
        }
    }
}
