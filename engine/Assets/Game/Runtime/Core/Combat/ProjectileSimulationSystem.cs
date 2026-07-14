using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Combat
{
    public sealed class ProjectileSimulationStepResult
    {
        internal static readonly ProjectileSimulationStepResult Empty =
            new ProjectileSimulationStepResult(Array.Empty<ProjectileImpact>());

        internal ProjectileSimulationStepResult(
            IEnumerable<ProjectileImpact> impacts)
        {
            Impacts = new List<ProjectileImpact>(impacts ??
                throw new ArgumentNullException(nameof(impacts))).AsReadOnly();
        }

        public IReadOnlyList<ProjectileImpact> Impacts { get; }
    }

    public sealed class ProjectileSimulationSystem
    {
        private const string BuffGateTargetId = "buff-gate";
        private const double CrossingEpsilon = 0.000000001d;

        public const double FixedStepSeconds = 1d / 60d;

        private readonly ProjectilePool _pool;
        private readonly BranchSlotLayout _layout;
        private readonly ObstacleQueueController _obstacles;
        private readonly EnemyFormationController _enemies;
        private readonly BuffGateController _gate;
        private readonly double _spawnProgress;
        private readonly double _obstacleProgress;
        private readonly double _gateProgress;
        private readonly double _maximumProgress;
        private readonly HashSet<string> _activeEnemyBatchIds =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly List<PendingImpact> _pendingImpacts =
            new List<PendingImpact>(64);
        private readonly List<ProjectileImpact> _impactScratch =
            new List<ProjectileImpact>(64);
        private readonly Dictionary<string, int> _obstacleDamage =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _enemyDamage =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _destroyedObstacles =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _destroyedEnemies =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<long> _consumedObstacles = new HashSet<long>();
        private readonly HashSet<long> _consumedEnemyBatches = new HashSet<long>();

        private long _activeEnemyBatchVersion;
        private bool _hasExplicitActiveEnemyBatch;
        private string _activeBossId;

        public ProjectileSimulationSystem(
            ProjectilePool pool,
            BranchSlotLayout layout,
            ObstacleQueueController obstacles,
            EnemyFormationController enemies,
            BuffGateController gate,
            double spawnProgress,
            double obstacleProgress,
            double gateProgress,
            double maximumProgress)
        {
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _obstacles = obstacles ?? throw new ArgumentNullException(nameof(obstacles));
            _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            ValidateProgress(spawnProgress, nameof(spawnProgress), false);
            ValidateProgress(obstacleProgress, nameof(obstacleProgress), true);
            ValidateProgress(gateProgress, nameof(gateProgress), true);
            if (!IsFinite(maximumProgress) || maximumProgress <= spawnProgress)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumProgress));
            }

            _spawnProgress = spawnProgress;
            _obstacleProgress = obstacleProgress;
            _gateProgress = gateProgress;
            _maximumProgress = maximumProgress;
        }

        public IReadOnlyList<ProjectileState> Projectiles => _pool.Items;

        public long ActiveEnemyBatchVersion => _activeEnemyBatchVersion;

        public void SetActiveEnemyBatch(IEnumerable<string> enemyIds)
        {
            var nextIds = ValidateNormalEnemyIds(enemyIds, nameof(enemyIds));
            if (nextIds.Count == 0)
            {
                throw new ArgumentException(
                    "An active enemy batch cannot be empty.",
                    nameof(enemyIds));
            }

            BeginActiveEnemyBatch();
            foreach (var enemyId in nextIds)
            {
                _activeEnemyBatchIds.Add(enemyId);
            }
        }

        public void BeginActiveEnemyBatch()
        {
            BeginTargetGroup();
            _hasExplicitActiveEnemyBatch = true;
        }

        public void AddActiveEnemyRow(IEnumerable<string> enemyIds)
        {
            if (!_hasExplicitActiveEnemyBatch || _activeBossId != null)
            {
                throw new InvalidOperationException(
                    "BeginActiveEnemyBatch must be called before rows are added.");
            }

            var rowIds = ValidateNormalEnemyIds(enemyIds, nameof(enemyIds));
            if (rowIds.Count != BranchSlotLayout.RequiredSlotCount)
            {
                throw new ArgumentException(
                    "An active enemy row must contain exactly eight enemies.",
                    nameof(enemyIds));
            }

            var occupiedSlots = new bool[BranchSlotLayout.RequiredSlotCount];
            foreach (var enemyId in rowIds)
            {
                if (_activeEnemyBatchIds.Contains(enemyId))
                {
                    throw new ArgumentException(
                        "The enemy is already part of the active batch: " + enemyId,
                        nameof(enemyIds));
                }

                var enemy = _enemies.FindEnemy(enemyId);
                var slot = _layout.GetNearestSlotIndex(enemy.X);
                if (occupiedSlots[slot])
                {
                    throw new ArgumentException(
                        "An active enemy row must contain one enemy in every slot.",
                        nameof(enemyIds));
                }

                occupiedSlots[slot] = true;
            }

            foreach (var enemyId in rowIds)
            {
                _activeEnemyBatchIds.Add(enemyId);
            }
        }

        public void SetActiveBoss(string bossId)
        {
            if (string.IsNullOrWhiteSpace(bossId))
            {
                throw new ArgumentException("A boss id is required.", nameof(bossId));
            }

            var boss = _enemies.FindEnemy(bossId);
            if (boss == null || boss.Kind != EnemyKind.Boss)
            {
                throw new ArgumentException(
                    "The active boss id must identify a spawned boss: " + bossId,
                    nameof(bossId));
            }

            BeginTargetGroup();
            _activeBossId = bossId;
            _hasExplicitActiveEnemyBatch = true;
        }

        public void ClearActiveEnemyBatch()
        {
            _activeEnemyBatchIds.Clear();
            _activeBossId = null;
            _hasExplicitActiveEnemyBatch = false;
        }

        public IReadOnlyList<ProjectileState> SpawnVolley(
            long volleyId,
            int emitterId,
            CombatBranch branch,
            double speed,
            int damage,
            int penetration)
        {
            ValidateVolley(volleyId, emitterId, branch, speed, damage, penetration);
            if (_pool.AvailableCount < BranchSlotLayout.RequiredSlotCount)
            {
                throw new InvalidOperationException(
                    "The projectile pool cannot fit a complete eight-slot volley.");
            }

            var batchVersion = _hasExplicitActiveEnemyBatch
                ? _activeEnemyBatchVersion
                : 0L;
            var spawned = new List<ProjectileState>(BranchSlotLayout.RequiredSlotCount);
            var branchCenter = branch == CombatBranch.Left
                ? BranchSlotLayout.LeftBranchCenter
                : BranchSlotLayout.RightBranchCenter;
            const double slotCenter = 0.47d;
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                var projectile = _pool.Spawn(
                    volleyId,
                    emitterId,
                    branch,
                    slot,
                    branchCenter + (_layout.Coordinates[slot] - slotCenter),
                    _spawnProgress,
                    speed,
                    damage,
                    penetration,
                    batchVersion);
                if (projectile == null)
                {
                    throw new InvalidOperationException(
                        "The projectile pool failed after reserving a complete volley.");
                }

                spawned.Add(projectile);
            }

            return spawned.AsReadOnly();
        }

        public ProjectileSimulationStepResult StepFixed()
        {
            return Step(FixedStepSeconds);
        }

        public ProjectileSimulationStepResult Step(double deltaTime)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            }

            for (var index = 0; index < _pool.Items.Count; index++)
            {
                var projectile = _pool.Items[index];
                if (projectile.IsActive)
                {
                    projectile.Advance(deltaTime);
                }
            }

            _pendingImpacts.Clear();
            CollectPendingImpacts(_pendingImpacts);
            if (_pendingImpacts.Count == 0)
            {
                ReleaseExpiredProjectiles();
                return ProjectileSimulationStepResult.Empty;
            }

            var impacts = ApplyPendingImpacts(_pendingImpacts);
            ReleaseExpiredProjectiles();
            return new ProjectileSimulationStepResult(impacts);
        }

        private void CollectPendingImpacts(ICollection<PendingImpact> pending)
        {
            for (var index = 0; index < _pool.Items.Count; index++)
            {
                var projectile = _pool.Items[index];
                if (!projectile.IsActive)
                {
                    continue;
                }

                if (projectile.Branch == CombatBranch.Left)
                {
                    CollectLeftImpact(projectile, pending);
                }
                else
                {
                    CollectRightImpacts(projectile, pending);
                }
            }
        }

        private void CollectLeftImpact(
            ProjectileState projectile,
            ICollection<PendingImpact> pending)
        {
            var front = _obstacles.Front;
            if (front == null ||
                front.Status != ObstacleStatus.Attackable ||
                string.Equals(
                    projectile.LastImpactedObstacleId,
                    front.Id,
                    StringComparison.Ordinal) ||
                !Crossed(projectile, _obstacleProgress))
            {
                return;
            }

            pending.Add(new PendingImpact(
                projectile,
                ProjectileImpactKind.Obstacle,
                front.Id,
                BranchSlotLayout.LeftBranchCenter,
                _obstacleProgress));
        }

        private void CollectRightImpacts(
            ProjectileState projectile,
            ICollection<PendingImpact> pending)
        {
            if (_gate.State == BuffGateState.GateCharging &&
                Crossed(projectile, _gateProgress))
            {
                pending.Add(new PendingImpact(
                    projectile,
                    ProjectileImpactKind.BuffGate,
                    BuffGateTargetId,
                    BranchSlotLayout.RightBranchCenter,
                    _gateProgress));
                return;
            }

            var batchVersion = _hasExplicitActiveEnemyBatch
                ? _activeEnemyBatchVersion
                : 0L;
            if (projectile.TargetBatchVersion != batchVersion ||
                projectile.LastImpactedBatchVersion == batchVersion)
            {
                return;
            }

            if (_activeBossId != null)
            {
                var boss = _enemies.FindEnemy(_activeBossId);
                if (boss != null && boss.IsAlive && Crossed(projectile, boss.Progress))
                {
                    pending.Add(new PendingImpact(
                        projectile,
                        ProjectileImpactKind.Enemy,
                        boss.Id,
                        boss.X,
                        boss.Progress));
                }

                return;
            }

            var frontProgress = FindActiveBatchFrontProgress();
            if (!frontProgress.HasValue || !Crossed(projectile, frontProgress.Value))
            {
                return;
            }

            var enemies = _enemies.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (!IsActiveBatchEnemy(enemy) ||
                    _layout.GetNearestSlotIndex(enemy.X) != projectile.SlotIndex)
                {
                    continue;
                }

                pending.Add(new PendingImpact(
                    projectile,
                    ProjectileImpactKind.Enemy,
                    enemy.Id,
                    enemy.X,
                    enemy.Progress));
            }
        }

        private List<ProjectileImpact> ApplyPendingImpacts(
            IReadOnlyList<PendingImpact> pending)
        {
            _impactScratch.Clear();
            _obstacleDamage.Clear();
            _enemyDamage.Clear();
            _destroyedObstacles.Clear();
            _destroyedEnemies.Clear();
            _consumedObstacles.Clear();
            _consumedEnemyBatches.Clear();

            for (var index = 0; index < pending.Count; index++)
            {
                var hit = pending[index];
                if (hit.Kind == ProjectileImpactKind.Obstacle)
                {
                    AddDamage(_obstacleDamage, hit.TargetId, hit.Projectile.Damage);
                }
                else if (hit.Kind == ProjectileImpactKind.Enemy)
                {
                    AddDamage(_enemyDamage, hit.TargetId, hit.Projectile.Damage);
                }
            }

            foreach (var pair in _obstacleDamage)
            {
                var result = _obstacles.ApplyDamage(pair.Value, _obstacleProgress);
                if (result == ObstacleHitResult.Destroyed)
                {
                    _destroyedObstacles.Add(pair.Key);
                }
            }

            foreach (var pair in _enemyDamage)
            {
                if (_enemies.ApplyDamage(pair.Key, pair.Value))
                {
                    _destroyedEnemies.Add(pair.Key);
                }
            }

            for (var index = 0; index < pending.Count; index++)
            {
                var hit = pending[index];
                var projectile = hit.Projectile;
                var destroyed = false;
                switch (hit.Kind)
                {
                    case ProjectileImpactKind.BuffGate:
                        _gate.TryAbsorb(projectile);
                        break;
                    case ProjectileImpactKind.Obstacle:
                        destroyed = _destroyedObstacles.Contains(hit.TargetId);
                        if (_consumedObstacles.Add(projectile.Id))
                        {
                            projectile.MarkObstacleImpacted(hit.TargetId);
                            projectile.ConsumeImpact();
                        }

                        break;
                    case ProjectileImpactKind.Enemy:
                        destroyed = _destroyedEnemies.Contains(hit.TargetId);
                        if (_consumedEnemyBatches.Add(projectile.Id))
                        {
                            projectile.MarkBatchImpacted(projectile.TargetBatchVersion);
                            projectile.ConsumeImpact();
                        }

                        break;
                }

                _impactScratch.Add(new ProjectileImpact(
                    hit.Kind,
                    hit.TargetId,
                    destroyed,
                    projectile.Id,
                    projectile.VolleyId,
                    projectile.SlotIndex,
                    projectile.Damage,
                    hit.TargetX,
                    hit.TargetProgress));
            }

            return _impactScratch;
        }

        private double? FindActiveBatchFrontProgress()
        {
            double? front = null;
            var enemies = _enemies.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (!IsActiveBatchEnemy(enemy))
                {
                    continue;
                }

                if (!front.HasValue || enemy.Progress < front.Value)
                {
                    front = enemy.Progress;
                }
            }

            return front;
        }

        private bool IsActiveBatchEnemy(EnemyState enemy)
        {
            return enemy.IsAlive &&
                   enemy.Kind == EnemyKind.Normal &&
                   (!_hasExplicitActiveEnemyBatch ||
                    _activeEnemyBatchIds.Contains(enemy.Id));
        }

        private void BeginTargetGroup()
        {
            if (_activeEnemyBatchVersion == long.MaxValue)
            {
                throw new InvalidOperationException(
                    "Active target-group versions have been exhausted.");
            }

            _activeEnemyBatchVersion++;
            _activeEnemyBatchIds.Clear();
            _activeBossId = null;
        }

        private HashSet<string> ValidateNormalEnemyIds(
            IEnumerable<string> enemyIds,
            string parameterName)
        {
            if (enemyIds == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            var validated = new HashSet<string>(StringComparer.Ordinal);
            foreach (var enemyId in enemyIds)
            {
                if (string.IsNullOrWhiteSpace(enemyId))
                {
                    throw new ArgumentException(
                        "Active batch enemy ids cannot be null or whitespace.",
                        parameterName);
                }

                var enemy = _enemies.FindEnemy(enemyId);
                if (enemy == null || enemy.Kind != EnemyKind.Normal)
                {
                    throw new ArgumentException(
                        "The active batch contains an unknown normal enemy: " + enemyId,
                        parameterName);
                }

                if (!validated.Add(enemyId))
                {
                    throw new ArgumentException(
                        "The active batch contains a duplicate enemy id: " + enemyId,
                        parameterName);
                }
            }

            return validated;
        }

        private void ReleaseExpiredProjectiles()
        {
            for (var index = 0; index < _pool.Items.Count; index++)
            {
                var projectile = _pool.Items[index];
                if (projectile.IsActive &&
                    projectile.Progress + CrossingEpsilon >= _maximumProgress)
                {
                    _pool.Release(projectile);
                }
            }
        }

        private static bool Crossed(ProjectileState projectile, double progress)
        {
            return projectile.PreviousProgress <= progress + CrossingEpsilon &&
                   projectile.Progress + CrossingEpsilon >= progress;
        }

        private static void AddDamage(
            IDictionary<string, int> damageByTarget,
            string targetId,
            int damage)
        {
            damageByTarget.TryGetValue(targetId, out var current);
            damageByTarget[targetId] = checked(current + damage);
        }

        private static void ValidateVolley(
            long volleyId,
            int emitterId,
            CombatBranch branch,
            double speed,
            int damage,
            int penetration)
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

            if (!IsFinite(speed) || speed <= 0d)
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
        }

        private static void ValidateProgress(
            double value,
            string parameterName,
            bool allowOne)
        {
            if (!IsFinite(value) || value < 0d ||
                (allowOne ? value > 1d : value >= 1d))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private readonly struct PendingImpact
        {
            public PendingImpact(
                ProjectileState projectile,
                ProjectileImpactKind kind,
                string targetId,
                double targetX,
                double targetProgress)
            {
                Projectile = projectile;
                Kind = kind;
                TargetId = targetId;
                TargetX = targetX;
                TargetProgress = targetProgress;
            }

            public ProjectileState Projectile { get; }

            public ProjectileImpactKind Kind { get; }

            public string TargetId { get; }

            public double TargetX { get; }

            public double TargetProgress { get; }
        }
    }
}
