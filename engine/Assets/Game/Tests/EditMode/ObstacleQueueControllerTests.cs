using System;
using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class ObstacleQueueControllerTests
    {
        [Test]
        public void DestroyingFront_StartsRewardFlightAndProtectsRepositioningObstacle()
        {
            var queue = CreateQueue(2.0d);

            Assert.That(queue.Front.Id, Is.EqualTo("crate-1"));
            Assert.That(queue.Front.Status, Is.EqualTo(ObstacleStatus.Attackable));
            Assert.That(queue.ApplyDamage(10), Is.EqualTo(ObstacleHitResult.Destroyed));

            Assert.That(queue.Front.Id, Is.EqualTo("crate-2"));
            Assert.That(queue.Front.Status, Is.EqualTo(ObstacleStatus.Repositioning));
            Assert.That(queue.ApplyDamage(999), Is.EqualTo(ObstacleHitResult.Ignored));
            Assert.That(queue.Front.CurrentHealth, Is.EqualTo(20));
            Assert.That(queue.ActiveRewards.Count, Is.EqualTo(1));
            Assert.That(queue.ActiveRewards[0].RewardId, Is.EqualTo("attack-up"));
            Assert.That(queue.CollectArrivedRewards(), Is.Empty);
        }

        [Test]
        public void RewardAppliesOnlyAfterArrivalAndCanOverlapNextObstacleCombat()
        {
            var queue = CreateQueue(1.0d);
            queue.ApplyDamage(10);
            queue.CompleteRepositioning();
            queue.ApplyDamage(5);

            queue.StepRewards(0.75d);
            Assert.That(queue.Front.CurrentHealth, Is.EqualTo(15));
            Assert.That(queue.CollectArrivedRewards(), Is.Empty);
            queue.StepRewards(0.25d);

            var rewards = queue.CollectArrivedRewards();
            Assert.That(rewards, Is.EqualTo(new[] { "attack-up" }));
            Assert.That(queue.ActiveRewards, Is.Empty);
        }

        [Test]
        public void QueueAdvancesUntilCompleteAndRejectsInvalidTransitions()
        {
            var queue = CreateQueue(1.0d);

            Assert.Throws<InvalidOperationException>(() => queue.CompleteRepositioning());
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.ApplyDamage(0));
            queue.ApplyDamage(10);
            queue.CompleteRepositioning();
            Assert.That(queue.Front.Status, Is.EqualTo(ObstacleStatus.Attackable));
            Assert.That(queue.ApplyDamage(20), Is.EqualTo(ObstacleHitResult.Destroyed));
            Assert.That(queue.IsComplete, Is.True);
            Assert.That(queue.Front, Is.Null);
            Assert.That(queue.ApplyDamage(1), Is.EqualTo(ObstacleHitResult.Ignored));
        }

        private static ObstacleQueueController CreateQueue(double rewardTravelDuration)
        {
            return new ObstacleQueueController(
                new[]
                {
                    new ObstacleDefinition("crate-1", 10, "attack-up"),
                    new ObstacleDefinition("crate-2", 20, "fire-rate-up")
                },
                rewardTravelDuration);
        }
    }
}

