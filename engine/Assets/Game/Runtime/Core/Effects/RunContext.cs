using System;

namespace GuardBridge.Core.Effects
{
    public sealed class RunContext
    {
        private RunContext()
        {
            Attack = 18;
            PeopleCount = 1;
            BaseFireRate = 4.8d;
        }

        public int Attack { get; private set; }

        public int PeopleCount { get; private set; }

        public double BaseFireRate { get; }

        public double FireRateMultiplier { get; private set; } = 1d;

        public int Penetration { get; private set; }

        public double FireRate =>
            BaseFireRate * PeopleCount * FireRateMultiplier;

        public static RunContext CreateDefault()
        {
            return new RunContext();
        }

        public void MultiplyAttack(int factor)
        {
            Attack = checked(Attack * factor);
        }

        public void AddAttack(int amount)
        {
            Attack = checked(Attack + amount);
        }

        public void AddPerson()
        {
            PeopleCount = Math.Min(2, PeopleCount + 1);
        }

        public void AddFireRatePercent(int percent)
        {
            FireRateMultiplier += percent / 100d;
        }

        public void AddPenetration(int amount)
        {
            Penetration = checked(Penetration + amount);
        }
    }
}
