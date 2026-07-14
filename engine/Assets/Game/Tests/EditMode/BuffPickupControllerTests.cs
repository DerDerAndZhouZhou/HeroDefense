using GuardBridge.Core.Combat;
using GuardBridge.Core.Effects;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class BuffPickupControllerTests
    {
        [Test]
        public void ContactOnMatchingBranch_ConsumesOnceDisappearsAndAppliesEffect()
        {
            var context = RunContext.CreateDefault();
            var controller = new BuffPickupController(
                BuffEffectPipeline.CreateDefault(context));
            controller.Spawn(
                "combat-people",
                "people_plus_1",
                1,
                BuffPickupPhase.Combat,
                CombatBranch.Right,
                0.20d,
                1d);

            var collected = controller.Step(
                0.20d,
                CombatBranch.Right,
                17L);
            var repeated = controller.Step(
                1d,
                CombatBranch.Right,
                18L);

            Assert.That(collected.Count, Is.EqualTo(1));
            Assert.That(collected[0].Status, Is.EqualTo(BuffPickupStatus.Collected));
            Assert.That(collected[0].ConsumedTick, Is.EqualTo(17L));
            Assert.That(controller.ActivePickups, Is.Empty);
            Assert.That(context.PeopleCount, Is.EqualTo(2));
            Assert.That(repeated, Is.Empty);
            Assert.That(context.PeopleCount, Is.EqualTo(2));
        }

        [Test]
        public void ContactOnWrongBranch_MissesWithoutApplyingEffect()
        {
            var context = RunContext.CreateDefault();
            var controller = new BuffPickupController(
                BuffEffectPipeline.CreateDefault(context));
            controller.Spawn(
                "combat-attack",
                "attack_x2",
                1,
                BuffPickupPhase.Combat,
                CombatBranch.Right,
                0.20d,
                1d);

            var collected = controller.Step(
                0.20d,
                CombatBranch.Left,
                7L);

            Assert.That(collected, Is.Empty);
            Assert.That(controller.ActivePickups, Is.Empty);
            Assert.That(controller.LastResolved.Status, Is.EqualTo(BuffPickupStatus.Missed));
            Assert.That(context.Attack, Is.EqualTo(18));
        }

        [Test]
        public void AttackAndFireRatePickupsChangeRealProjectileInputs()
        {
            var context = RunContext.CreateDefault();
            var controller = new BuffPickupController(
                BuffEffectPipeline.CreateDefault(context));
            controller.Spawn(
                "attack",
                "attack_x2",
                1,
                BuffPickupPhase.Opening,
                CombatBranch.Left,
                0.10d,
                1d);
            controller.Step(0.10d, CombatBranch.Left, 1L);
            controller.Spawn(
                "rate",
                "reward_fire_rate",
                5,
                BuffPickupPhase.Combat,
                CombatBranch.Right,
                0.10d,
                1d);
            controller.Step(0.10d, CombatBranch.Right, 2L);

            Assert.That(context.Attack, Is.EqualTo(36));
            Assert.That(context.FireRate, Is.EqualTo(5.04d).Within(0.000001d));
        }
    }
}
