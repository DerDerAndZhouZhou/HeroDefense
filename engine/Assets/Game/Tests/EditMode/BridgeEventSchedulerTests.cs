using System.Linq;
using GuardBridge.Core.Generation;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class BridgeEventSchedulerTests
    {
        [Test]
        public void Scheduler_NeverEmitsThreeIdenticalEvents()
        {
            var scheduler = new BridgeEventScheduler(77);
            var kinds = Enumerable.Range(0, 30)
                .Select(_ => scheduler.ChooseNext(0, false).Kind)
                .ToArray();

            for (var index = 2; index < kinds.Length; index++)
            {
                Assert.That(
                    kinds[index] == kinds[index - 1] &&
                    kinds[index] == kinds[index - 2],
                    Is.False);
            }
        }

        [Test]
        public void SixteenLivingEnemiesForceBuffToWaitForNaturalClear()
        {
            var scheduler = new BridgeEventScheduler(2);

            var decision = scheduler.ChooseNext(16, false);

            Assert.That(decision.Kind, Is.EqualTo(BridgeEventKind.RollingGemBuff));
            Assert.That(decision.CanSpawnNow, Is.False);
        }

        [Test]
        public void FinaleBossWaitsForZeroLivingEnemies()
        {
            var scheduler = new BridgeEventScheduler(3);

            var waiting = scheduler.ChooseNext(1, true);
            var ready = scheduler.ChooseNext(0, true);

            Assert.That(waiting.Kind, Is.EqualTo(BridgeEventKind.FinaleBoss));
            Assert.That(waiting.CanSpawnNow, Is.False);
            Assert.That(ready.Kind, Is.EqualTo(BridgeEventKind.FinaleBoss));
            Assert.That(ready.CanSpawnNow, Is.True);
        }
    }
}

