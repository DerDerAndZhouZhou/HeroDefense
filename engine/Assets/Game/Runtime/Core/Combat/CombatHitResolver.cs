using System;
using System.Collections.Generic;
using GuardBridge.Core.Pathing;

namespace GuardBridge.Core.Combat
{
    public sealed class CombatHitResolver
    {
        private const string BuffGateTargetId = "buff-gate";
        private readonly ProjectilePool _pool;
        private readonly BridgePath _path;
        private readonly ObstacleQueueController _obstacles;
        private readonly EnemyFormationController _enemies;
        private readonly BuffGateController _gate;
        private readonly double _laneTolerance;
        private readonly BranchSlotLayout _logicalLayout;

        public CombatHitResolver(
            ProjectilePool pool,
            BridgePath path,
            ObstacleQueueController obstacles,
            EnemyFormationController enemies,
            BuffGateController gate,
            double laneTolerance)
        {
            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _obstacles = obstacles ?? throw new ArgumentNullException(nameof(obstacles));
            _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            if (!IsFinite(laneTolerance) || laneTolerance < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(laneTolerance));
            }

            _laneTolerance = laneTolerance;
            _logicalLayout = null;
        }

        public CombatHitResolver(
            BranchSlotLayout layout,
            ObstacleQueueController obstacles,
            EnemyFormationController enemies,
            BuffGateController gate)
        {
            _logicalLayout = layout ?? throw new ArgumentNullException(nameof(layout));
            _obstacles = obstacles ?? throw new ArgumentNullException(nameof(obstacles));
            _enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _pool = null;
            _path = null;
            _laneTolerance = 0d;
        }

        public BranchAttackResult Resolve(VolleyIntent intent)
        {
            intent.Validate();
            if (_logicalLayout == null)
            {
                throw new InvalidOperationException(
                    "This resolver was not configured for logical branch attacks.");
            }

            if (intent.Branch == CombatBranch.Left)
            {
                return ResolveLeftVolley(intent);
            }

            return ResolveRightVolley(intent);
        }

        public ProjectileImpact Resolve(
            ProjectileState projectile,
            double obstacleProgress,
            double gateProgress)
        {
            if (projectile == null)
            {
                throw new ArgumentNullException(nameof(projectile));
            }

            if (_pool == null || _path == null)
            {
                throw new InvalidOperationException(
                    "This resolver was not configured for projectile impacts.");
            }

            ValidateTargetProgress(obstacleProgress, nameof(obstacleProgress));
            ValidateTargetProgress(gateProgress, nameof(gateProgress));
            if (!projectile.IsActive)
            {
                return ProjectileImpact.NoImpact;
            }

            var segment = _path.ResolveProjectileSegment(
                projectile.Progress,
                projectile.X);
            if (segment == BridgeSegment.SharedApproach)
            {
                return ProjectileImpact.NoImpact;
            }

            if (segment == BridgeSegment.LeftBranch)
            {
                return ResolveObstacle(projectile, obstacleProgress);
            }

            return ResolveRightBranch(projectile, gateProgress);
        }

        private ProjectileImpact ResolveObstacle(
            ProjectileState projectile,
            double obstacleProgress)
        {
            var front = _obstacles.Front;
            if (front == null ||
                front.Status != ObstacleStatus.Attackable ||
                projectile.Progress < obstacleProgress)
            {
                return ProjectileImpact.NoImpact;
            }

            var result = _obstacles.ApplyDamage(projectile.Damage);
            _pool.Release(projectile);
            return new ProjectileImpact(
                ProjectileImpactKind.Obstacle,
                front.Id,
                result == ObstacleHitResult.Destroyed);
        }

        private BranchAttackResult ResolveLeftVolley(VolleyIntent intent)
        {
            var front = _obstacles.Front;
            if (front == null || front.Status != ObstacleStatus.Attackable)
            {
                return new BranchAttackResult(intent.Id, intent.Branch, 0, false, false);
            }

            var hit = _obstacles.ApplyDamage(intent.Damage);
            var damagedCount = hit == ObstacleHitResult.Ignored ? 0 : 1;
            return new BranchAttackResult(
                intent.Id,
                intent.Branch,
                damagedCount,
                false,
                false);
        }

        private BranchAttackResult ResolveRightVolley(VolleyIntent intent)
        {
            if (_gate.State == BuffGateState.GateCharging)
            {
                var logicalProjectile = new ProjectileState();
                logicalProjectile.Activate(
                    intent.Id,
                    intent.ForwardX,
                    0d,
                    0d,
                    intent.Damage);
                if (_gate.TryAbsorb(logicalProjectile))
                {
                    return new BranchAttackResult(
                        intent.Id,
                        intent.Branch,
                        0,
                        true,
                        false);
                }
            }

            var damagedCount = 0;
            for (var slot = 0; slot < BranchSlotLayout.RequiredSlotCount; slot++)
            {
                var targets = FindLivingEnemiesInSlot(slot);
                var targetCount = Math.Min(targets.Count, intent.Penetration + 1);
                for (var targetIndex = 0; targetIndex < targetCount; targetIndex++)
                {
                    _enemies.ApplyDamage(targets[targetIndex].Id, intent.Damage);
                    damagedCount++;
                }
            }

            return new BranchAttackResult(
                intent.Id,
                intent.Branch,
                damagedCount,
                false,
                false);
        }

        private List<EnemyState> FindLivingEnemiesInSlot(int slot)
        {
            var targets = new List<EnemyState>();
            var enemies = _enemies.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (enemy.IsAlive && _logicalLayout.GetNearestSlotIndex(enemy.X) == slot)
                {
                    targets.Add(enemy);
                }
            }

            targets.Sort(CompareByDistanceThenId);
            return targets;
        }

        private static int CompareByDistanceThenId(EnemyState left, EnemyState right)
        {
            var progressComparison = left.Progress.CompareTo(right.Progress);
            return progressComparison != 0
                ? progressComparison
                : string.CompareOrdinal(left.Id, right.Id);
        }

        private ProjectileImpact ResolveRightBranch(
            ProjectileState projectile,
            double gateProgress)
        {
            var closestEnemy = FindClosestReachedEnemy(projectile);
            var gateReached = _gate.State == BuffGateState.GateCharging &&
                              projectile.Progress >= gateProgress;
            if (gateReached &&
                (closestEnemy == null || gateProgress <= closestEnemy.Progress))
            {
                if (_gate.TryAbsorb(projectile))
                {
                    return new ProjectileImpact(
                        ProjectileImpactKind.BuffGate,
                        BuffGateTargetId,
                        false);
                }
            }

            if (closestEnemy == null)
            {
                return ProjectileImpact.NoImpact;
            }

            var destroyed = _enemies.ApplyDamage(closestEnemy.Id, projectile.Damage);
            _pool.Release(projectile);
            return new ProjectileImpact(
                ProjectileImpactKind.Enemy,
                closestEnemy.Id,
                destroyed);
        }

        private EnemyState FindClosestReachedEnemy(ProjectileState projectile)
        {
            EnemyState closest = null;
            var enemies = _enemies.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                var enemy = enemies[index];
                if (!enemy.IsAlive ||
                    enemy.Progress > projectile.Progress ||
                    Math.Abs(enemy.X - projectile.X) > _laneTolerance)
                {
                    continue;
                }

                if (closest == null || enemy.Progress < closest.Progress)
                {
                    closest = enemy;
                }
            }

            return closest;
        }

        private static void ValidateTargetProgress(double progress, string parameterName)
        {
            if (!IsFinite(progress) || progress < 0d || progress > 1d)
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
