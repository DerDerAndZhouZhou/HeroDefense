using System;

namespace GuardBridge.Core.Combat
{
    public enum EnemyKind
    {
        Normal = 0,
        Boss = 1
    }

    public sealed class EnemyState
    {
        internal EnemyState(EnemySpawnSpec spec, EnemyKind kind)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Kind = kind;
            X = spec.X;
            Progress = spec.StartProgress;
            CurrentHealth = spec.MaximumHealth;
        }

        public EnemySpawnSpec Spec { get; }

        public string Id => Spec.Id;

        public EnemyKind Kind { get; }

        public double X { get; private set; }

        public double Progress { get; private set; }

        public int CurrentHealth { get; private set; }

        public int MaximumHealth => Spec.MaximumHealth;

        public bool IsAlive => CurrentHealth > 0;

        internal void Step(double deltaTime, double splitProgress, double playerX)
        {
            if (!IsAlive)
            {
                return;
            }

            Progress = Math.Max(0d, Progress - (Spec.ForwardSpeed * deltaTime));
            if (Progress <= splitProgress)
            {
                X = MoveTowards(X, playerX, Spec.ChaseSpeed * deltaTime);
            }
        }

        internal bool ApplyDamage(int damage)
        {
            if (!IsAlive)
            {
                return false;
            }

            CurrentHealth = Math.Max(0, CurrentHealth - damage);
            return CurrentHealth == 0;
        }

        private static double MoveTowards(double current, double target, double maximumDelta)
        {
            var difference = target - current;
            if (Math.Abs(difference) <= maximumDelta)
            {
                return target;
            }

            return current + (Math.Sign(difference) * maximumDelta);
        }
    }
}

