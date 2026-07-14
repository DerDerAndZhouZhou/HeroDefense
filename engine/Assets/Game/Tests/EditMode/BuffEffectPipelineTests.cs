using GuardBridge.Core.Effects;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class BuffEffectPipelineTests
    {
        [Test]
        public void OpeningEffects_ApplyInOrder_AndPeopleCapsAtTwo()
        {
            var context = RunContext.CreateDefault();
            var pipeline = BuffEffectPipeline.CreateDefault(context);
            pipeline.Apply("attack_x2", 1);
            pipeline.Apply("attack_plus_2", 1);
            pipeline.Apply("people_plus_1", 1);
            pipeline.Apply("people_plus_1", 1);

            Assert.That(context.Attack, Is.EqualTo(38));
            Assert.That(context.PeopleCount, Is.EqualTo(2));
            Assert.That(context.FireRate, Is.EqualTo(9.6d).Within(0.001d));
        }

        [Test]
        public void RewardAndGateEffects_UseSamePipeline()
        {
            var context = RunContext.CreateDefault();
            var pipeline = BuffEffectPipeline.CreateDefault(context);
            pipeline.Apply("reward_fire_rate", 2);
            pipeline.Apply("gate_attack", 7);

            Assert.That(context.FireRate, Is.GreaterThan(4.8d));
            Assert.That(context.Attack, Is.EqualTo(25));
        }

        [Test]
        public void UnknownEffect_ThrowsWithIdInMessage()
        {
            var pipeline = BuffEffectPipeline.CreateDefault(
                RunContext.CreateDefault());

            var exception = Assert.Throws<System.ArgumentException>(
                () => pipeline.Apply("missing_effect", 1));

            Assert.That(exception.Message, Does.Contain("missing_effect"));
        }
    }
}
