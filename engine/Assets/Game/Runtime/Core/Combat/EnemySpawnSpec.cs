using System;

namespace GuardBridge.Core.Combat
{
    public sealed class EnemySpawnSpec
    {
        public EnemySpawnSpec(
            string id,
            double x,
            double startProgress,
            double forwardSpeed,
            double chaseSpeed,
            int maximumHealth,
            string archetypeId = "default")
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("An enemy id is required.", nameof(id));
            }

            if (startProgress <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(startProgress));
            }

            if (forwardSpeed <= 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(forwardSpeed));
            }

            if (chaseSpeed < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(chaseSpeed));
            }

            if (maximumHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            }

            if (string.IsNullOrWhiteSpace(archetypeId))
            {
                throw new ArgumentException(
                    "An enemy archetype id is required.",
                    nameof(archetypeId));
            }

            Id = id;
            X = x;
            StartProgress = startProgress;
            ForwardSpeed = forwardSpeed;
            ChaseSpeed = chaseSpeed;
            MaximumHealth = maximumHealth;
            ArchetypeId = archetypeId;
        }

        public string Id { get; }

        public double X { get; }

        public double StartProgress { get; }

        public double ForwardSpeed { get; }

        public double ChaseSpeed { get; }

        public int MaximumHealth { get; }

        public string ArchetypeId { get; }
    }
}
