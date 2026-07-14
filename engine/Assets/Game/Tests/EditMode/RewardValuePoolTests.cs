using System.Linq;
using GuardBridge.Core.Generation;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class RewardValuePoolTests
    {
        [Test]
        public void RewardPool_DrawsThreeUniqueApprovedValues()
        {
            var values = RewardValuePool.DrawThree(123);

            Assert.That(values.Count, Is.EqualTo(3));
            Assert.That(values.Distinct().Count(), Is.EqualTo(3));
            Assert.That(
                values.All(value => RewardValuePool.ApprovedValues.Contains(value)),
                Is.True);
        }

        [Test]
        public void RewardPool_IsDeterministicAndDoesNotExposeMutableSource()
        {
            var first = RewardValuePool.DrawThree(99);
            var second = RewardValuePool.DrawThree(99);

            Assert.That(first, Is.EqualTo(second));
            Assert.That(
                RewardValuePool.ApprovedValues,
                Is.EqualTo(new[] { 300000, 165000, 150000, 98892 }));
        }
    }
}
