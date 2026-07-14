namespace GuardBridge.Core.Combat
{
    public enum ProjectileImpactKind
    {
        None = 0,
        Obstacle = 1,
        Enemy = 2,
        BuffGate = 3
    }

    public readonly struct ProjectileImpact
    {
        public ProjectileImpact(
            ProjectileImpactKind kind,
            string targetId,
            bool targetDestroyed)
            : this(kind, targetId, targetDestroyed, 0L, 0L, -1, 0)
        {
        }

        public ProjectileImpact(
            ProjectileImpactKind kind,
            string targetId,
            bool targetDestroyed,
            long projectileId,
            long volleyId,
            int slotIndex,
            int damage)
            : this(
                kind,
                targetId,
                targetDestroyed,
                projectileId,
                volleyId,
                slotIndex,
                damage,
                double.NaN,
                double.NaN)
        {
        }

        public ProjectileImpact(
            ProjectileImpactKind kind,
            string targetId,
            bool targetDestroyed,
            long projectileId,
            long volleyId,
            int slotIndex,
            int damage,
            double targetX,
            double targetProgress)
        {
            Kind = kind;
            TargetId = targetId;
            TargetDestroyed = targetDestroyed;
            ProjectileId = projectileId;
            VolleyId = volleyId;
            SlotIndex = slotIndex;
            Damage = damage;
            TargetX = targetX;
            TargetProgress = targetProgress;
        }

        public ProjectileImpactKind Kind { get; }

        public string TargetId { get; }

        public bool TargetDestroyed { get; }

        public long ProjectileId { get; }

        public long VolleyId { get; }

        public int SlotIndex { get; }

        public int Damage { get; }

        public double TargetX { get; }

        public double TargetProgress { get; }

        public static ProjectileImpact NoImpact => new ProjectileImpact(
            ProjectileImpactKind.None,
            null,
            false);
    }
}
