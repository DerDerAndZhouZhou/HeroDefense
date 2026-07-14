using System;
using System.Collections.Generic;
using GuardBridge.Core.Combat;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;

namespace GuardBridge.Core.Session
{
    public sealed class RunEnemySnapshot
    {
        internal RunEnemySnapshot(EnemyState enemy)
        {
            Id = enemy.Id;
            Kind = enemy.Kind;
            ArchetypeId = enemy.Spec.ArchetypeId;
            X = enemy.X;
            Progress = enemy.Progress;
            CurrentHealth = enemy.CurrentHealth;
            MaximumHealth = enemy.MaximumHealth;
        }

        public string Id { get; }

        public EnemyKind Kind { get; }

        public string ArchetypeId { get; }

        public double X { get; }

        public double Progress { get; }

        public int CurrentHealth { get; }

        public int MaximumHealth { get; }

        public bool IsAlive => CurrentHealth > 0;
    }

    public sealed class RunEnemyRowSnapshot
    {
        internal RunEnemyRowSnapshot(
            int rowIndex,
            IEnumerable<RunEnemySnapshot> enemies)
        {
            if (rowIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rowIndex));
            }

            RowIndex = rowIndex;
            Enemies = new List<RunEnemySnapshot>(enemies ??
                throw new ArgumentNullException(nameof(enemies))).AsReadOnly();
        }

        public int RowIndex { get; }

        public IReadOnlyList<RunEnemySnapshot> Enemies { get; }
    }

    public sealed class RunProjectileSnapshot
    {
        internal RunProjectileSnapshot(ProjectileState projectile)
        {
            if (projectile == null)
            {
                throw new ArgumentNullException(nameof(projectile));
            }

            Id = projectile.Id;
            VolleyId = projectile.VolleyId;
            EmitterId = projectile.EmitterId;
            Branch = projectile.Branch;
            SlotIndex = projectile.SlotIndex;
            X = projectile.X;
            Progress = projectile.Progress;
            Speed = projectile.Speed;
            Damage = projectile.Damage;
        }

        public long Id { get; }
        public long VolleyId { get; }
        public int EmitterId { get; }
        public CombatBranch Branch { get; }
        public int SlotIndex { get; }
        public double X { get; }
        public double Progress { get; }
        public double Speed { get; }
        public int Damage { get; }
    }

    public sealed class RunBuffPickupSnapshot
    {
        internal RunBuffPickupSnapshot(BuffPickupState pickup)
        {
            Id = pickup.Id;
            EffectId = pickup.EffectId;
            Magnitude = pickup.Magnitude;
            Phase = pickup.Phase;
            Branch = pickup.Branch;
            Progress = pickup.Progress;
            Status = pickup.Status;
        }

        public string Id { get; }
        public string EffectId { get; }
        public int Magnitude { get; }
        public BuffPickupPhase Phase { get; }
        public CombatBranch Branch { get; }
        public double Progress { get; }
        public BuffPickupStatus Status { get; }
    }

    public enum RunSessionEventKind
    {
        PhaseChanged = 0,
        VolleyRequested = 1,
        NormalRowSpawnRequested = 2,
        RewardPickup = 3,
        RewardApplied = 4,
        GateAppeared = 5,
        GateApplied = 6,
        BossAppeared = 7,
        BossDied = 8,
        RunWon = 9,
        RunFailed = 10,
        ProjectileSpawned = 11,
        ProjectileImpacted = 12,
        BuffPickupAppeared = 13,
        BuffPickupCollected = 14,
        BuffPickupMissed = 15
    }

    public sealed class RunSessionEvent
    {
        internal RunSessionEvent(
            long sequenceId,
            RunSessionEventKind kind,
            GameFlowPhase phase,
            string contentId,
            CombatBranch? branch,
            VolleyIntent? volley,
            BranchAttackResult? attackResult,
            int magnitude,
            ProjectileImpact? projectileImpact)
        {
            SequenceId = sequenceId;
            Kind = kind;
            Phase = phase;
            ContentId = contentId;
            Branch = branch;
            Volley = volley;
            AttackResult = attackResult;
            Magnitude = magnitude;
            ProjectileImpact = projectileImpact;
        }

        public long SequenceId { get; }

        public RunSessionEventKind Kind { get; }

        public GameFlowPhase Phase { get; }

        public string ContentId { get; }

        public CombatBranch? Branch { get; }

        public VolleyIntent? Volley { get; }

        public BranchAttackResult? AttackResult { get; }

        public int Magnitude { get; }

        public ProjectileImpact? ProjectileImpact { get; }

        public override string ToString()
        {
            return SequenceId + ":" + Kind + ":" + Phase + ":" +
                (ContentId ?? string.Empty) + ":" +
                (Branch.HasValue ? Branch.Value.ToString() : string.Empty) + ":" +
                (Volley.HasValue ? Volley.Value.Id.ToString() : string.Empty) + ":" +
                Magnitude;
        }
    }

    public sealed class RunSessionSnapshot
    {
        internal RunSessionSnapshot(
            long sequenceId,
            long lastEventSequenceId,
            GameFlowPhase phase,
            double elapsedTime,
            double scheduledTime,
            double pendingTime,
            double openingProgress,
            IEnumerable<string> openingBuffIds,
            int attack,
            int peopleCount,
            double fireRate,
            int penetration,
            CombatBranch selectedBranch,
            CombatBranch currentBranch,
            RunEventCard activeEvent,
            LeftLaneSnapshot leftLane,
            RightLaneSnapshot rightLane,
            IEnumerable<RunEnemyRowSnapshot> enemyRows,
            IEnumerable<RunEnemySnapshot> enemies,
            IEnumerable<RunProjectileSnapshot> projectiles,
            IEnumerable<RunBuffPickupSnapshot> combatBuffPickups,
            RunEnemySnapshot boss,
            bool gateActive,
            bool bossActive,
            RunOutcome? result)
        {
            SequenceId = sequenceId;
            LastEventSequenceId = lastEventSequenceId;
            Phase = phase;
            ElapsedTime = elapsedTime;
            ScheduledTime = scheduledTime;
            PendingTime = pendingTime;
            OpeningProgress = openingProgress;
            OpeningBuffIds = new List<string>(openingBuffIds ??
                throw new ArgumentNullException(nameof(openingBuffIds))).AsReadOnly();
            Attack = attack;
            PeopleCount = peopleCount;
            FireRate = fireRate;
            Penetration = penetration;
            SelectedBranch = selectedBranch;
            CurrentBranch = currentBranch;
            ActiveEvent = activeEvent;
            LeftLane = leftLane;
            RightLane = rightLane;
            EnemyRows = new List<RunEnemyRowSnapshot>(enemyRows ??
                throw new ArgumentNullException(nameof(enemyRows))).AsReadOnly();
            Enemies = new List<RunEnemySnapshot>(enemies ??
                throw new ArgumentNullException(nameof(enemies))).AsReadOnly();
            Projectiles = new List<RunProjectileSnapshot>(projectiles ??
                throw new ArgumentNullException(nameof(projectiles))).AsReadOnly();
            CombatBuffPickups = new List<RunBuffPickupSnapshot>(
                combatBuffPickups ??
                throw new ArgumentNullException(nameof(combatBuffPickups))).AsReadOnly();
            Boss = boss;
            GateActive = gateActive;
            BossActive = bossActive;
            Result = result;
        }

        public long SequenceId { get; }

        public long LastEventSequenceId { get; }

        public GameFlowPhase Phase { get; }

        public double ElapsedTime { get; }

        public double ScheduledTime { get; }

        public double PendingTime { get; }

        public double OpeningProgress { get; }

        public IReadOnlyList<string> OpeningBuffIds { get; }

        public int Attack { get; }

        public int PeopleCount { get; }

        public double FireRate { get; }

        public int Penetration { get; }

        public CombatBranch SelectedBranch { get; }

        public CombatBranch CurrentBranch { get; }

        public RunEventCard ActiveEvent { get; }

        public LeftLaneSnapshot LeftLane { get; }

        public RightLaneSnapshot RightLane { get; }

        public IReadOnlyList<RunEnemyRowSnapshot> EnemyRows { get; }

        public IReadOnlyList<RunEnemySnapshot> Enemies { get; }

        public IReadOnlyList<RunProjectileSnapshot> Projectiles { get; }

        public IReadOnlyList<RunBuffPickupSnapshot> CombatBuffPickups { get; }

        public RunEnemySnapshot Boss { get; }

        public bool GateActive { get; }

        public bool BossActive { get; }

        public RunOutcome? Result { get; }
    }
}
