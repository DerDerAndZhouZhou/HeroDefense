using System;

namespace GuardBridge.Core.Combat
{
    public readonly struct VolleyIntent
    {
        public VolleyIntent(
            long id,
            double firedAt,
            CombatBranch branch,
            int emitterId,
            int damage,
            int penetration,
            double forwardX)
        {
            Validate(id, firedAt, branch, emitterId, damage, penetration, forwardX);
            Id = id;
            FiredAt = firedAt;
            Branch = branch;
            EmitterId = emitterId;
            Damage = damage;
            Penetration = penetration;
            ForwardX = forwardX;
        }

        public long Id { get; }

        public double FiredAt { get; }

        public CombatBranch Branch { get; }

        public int EmitterId { get; }

        public int Damage { get; }

        public int Penetration { get; }

        public double ForwardX { get; }

        internal void Validate()
        {
            Validate(Id, FiredAt, Branch, EmitterId, Damage, Penetration, ForwardX);
        }

        private static void Validate(
            long id,
            double firedAt,
            CombatBranch branch,
            int emitterId,
            int damage,
            int penetration,
            double forwardX)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }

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

            if (damage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }

            if (penetration < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(penetration));
            }

            if (!IsFinite(forwardX))
            {
                throw new ArgumentOutOfRangeException(nameof(forwardX));
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
