using System;
using System.Collections.Generic;
using GuardBridge.Core.Effects;

namespace GuardBridge.Core.Combat
{
    public readonly struct BranchAttackResult
    {
        internal BranchAttackResult(
            long volleyId,
            CombatBranch branch,
            int damagedTargetCount,
            bool absorbedByBuffGate,
            bool alreadyResolved)
        {
            VolleyId = volleyId;
            Branch = branch;
            DamagedTargetCount = damagedTargetCount;
            AbsorbedByBuffGate = absorbedByBuffGate;
            AlreadyResolved = alreadyResolved;
        }

        public long VolleyId { get; }

        public CombatBranch Branch { get; }

        public int DamagedTargetCount { get; }

        public bool AbsorbedByBuffGate { get; }

        public bool AlreadyResolved { get; }
    }

    public sealed class LaneAttackSystem
    {
        private readonly CombatHitResolver _resolver;
        private readonly Func<int> _damageProvider;
        private readonly Func<int> _penetrationProvider;
        private readonly HashSet<long> _resolvedVolleyIds = new HashSet<long>();
        private long _nextVolleyId = 1;

        public LaneAttackSystem(
            BranchSlotLayout layout,
            ObstacleQueueController obstacles,
            EnemyFormationController enemies,
            BuffGateController gate,
            int damage,
            int penetration)
            : this(
                layout,
                obstacles,
                enemies,
                gate,
                () => damage,
                () => penetration)
        {
            ValidateStats(damage, penetration);
        }

        public LaneAttackSystem(
            BranchSlotLayout layout,
            ObstacleQueueController obstacles,
            EnemyFormationController enemies,
            BuffGateController gate,
            RunContext context)
            : this(
                layout,
                obstacles,
                enemies,
                gate,
                () => context.Attack,
                () => context.Penetration)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }
        }

        private LaneAttackSystem(
            BranchSlotLayout layout,
            ObstacleQueueController obstacles,
            EnemyFormationController enemies,
            BuffGateController gate,
            Func<int> damageProvider,
            Func<int> penetrationProvider)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (obstacles == null)
            {
                throw new ArgumentNullException(nameof(obstacles));
            }

            if (enemies == null)
            {
                throw new ArgumentNullException(nameof(enemies));
            }

            if (gate == null)
            {
                throw new ArgumentNullException(nameof(gate));
            }

            if (enemies.NormalRowSize != BranchSlotLayout.RequiredSlotCount)
            {
                throw new ArgumentException(
                    "The enemy formation must use exactly eight slots.",
                    nameof(enemies));
            }

            _resolver = new CombatHitResolver(layout, obstacles, enemies, gate);
            _damageProvider = damageProvider ??
                throw new ArgumentNullException(nameof(damageProvider));
            _penetrationProvider = penetrationProvider ??
                throw new ArgumentNullException(nameof(penetrationProvider));
        }

        public VolleyIntent Emit(double firedAt, CombatBranch branch, int emitterId)
        {
            if (!IsFinite(firedAt) || firedAt < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(firedAt));
            }

            if (branch != CombatBranch.Left && branch != CombatBranch.Right)
            {
                throw new ArgumentException("A known combat branch is required.", nameof(branch));
            }

            if (emitterId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(emitterId));
            }

            if (_nextVolleyId == long.MaxValue)
            {
                throw new InvalidOperationException("Volley ids have been exhausted.");
            }

            var forwardX = branch == CombatBranch.Left
                ? BranchSlotLayout.LeftBranchCenter
                : BranchSlotLayout.RightBranchCenter;
            var damage = _damageProvider();
            var penetration = _penetrationProvider();
            ValidateStats(damage, penetration);
            return new VolleyIntent(
                _nextVolleyId++,
                firedAt,
                branch,
                emitterId,
                damage,
                penetration,
                forwardX);
        }

        public BranchAttackResult Resolve(VolleyIntent intent)
        {
            intent.Validate();
            if (_resolvedVolleyIds.Contains(intent.Id))
            {
                return new BranchAttackResult(
                    intent.Id,
                    intent.Branch,
                    0,
                    false,
                    true);
            }

            var result = _resolver.Resolve(intent);
            _resolvedVolleyIds.Add(intent.Id);
            return result;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static void ValidateStats(int damage, int penetration)
        {
            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            if (penetration < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(penetration));
            }
        }
    }
}
