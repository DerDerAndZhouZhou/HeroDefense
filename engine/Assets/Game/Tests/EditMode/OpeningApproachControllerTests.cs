using System;
using GuardBridge.Core.Approach;
using GuardBridge.Core.Generation;
using GuardBridge.Core.Progress;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class OpeningApproachControllerTests
    {
        [Test]
        public void BeginIncrementsChallengeExactlyOnceAndLocksInvalidTransitions()
        {
            var progress = new PlayerProgress(5, 2);
            var approach = CreateApproach();

            Assert.That(approach.State, Is.EqualTo(OpeningApproachState.Ready));
            Assert.Throws<InvalidOperationException>(() => approach.Step(1d));
            approach.Begin(progress);

            Assert.That(progress.ChallengeCount, Is.EqualTo(6));
            Assert.That(approach.State, Is.EqualTo(OpeningApproachState.Travelling));
            Assert.Throws<InvalidOperationException>(() => approach.Begin(progress));
            Assert.That(progress.ChallengeCount, Is.EqualTo(6));
        }

        [Test]
        public void CollectsExactlyOneBuffPerGroupFromCurrentLaneInOrder()
        {
            var approach = CreateApproach();
            approach.Begin(new PlayerProgress());

            Assert.That(approach.Step(2.5d), Is.EqualTo(new[] { "left-1" }));
            approach.SelectLane(ApproachLane.Right);
            Assert.That(approach.Step(2.5d), Is.EqualTo(new[] { "right-2" }));
            approach.SelectLane(ApproachLane.Left);
            Assert.That(approach.Step(2.5d), Is.EqualTo(new[] { "left-3" }));
            Assert.That(approach.Step(2.5d), Is.Empty);

            Assert.That(approach.CollectedBuffIds,
                Is.EqualTo(new[] { "left-1", "right-2", "left-3" }));
            Assert.That(approach.State, Is.EqualTo(OpeningApproachState.BridgeReady));
            Assert.Throws<InvalidOperationException>(() =>
                approach.SelectLane(ApproachLane.Right));
        }

        [Test]
        public void LargeStepCollectsEachGroupOnceAndConfigurationRequiresThreeThresholds()
        {
            var approach = CreateApproach();
            approach.Begin(new PlayerProgress());
            approach.SelectLane(ApproachLane.Right);

            Assert.That(approach.Step(10d),
                Is.EqualTo(new[] { "right-1", "right-2", "right-3" }));
            Assert.That(approach.State, Is.EqualTo(OpeningApproachState.BridgeReady));
            Assert.Throws<ArgumentException>(() =>
                new OpeningApproachConfig(10d, new[] { 0.25d, 0.5d }));
            Assert.Throws<ArgumentException>(() =>
                new OpeningApproachConfig(10d, new[] { 0.25d, 0.25d, 0.75d }));
        }

        private static OpeningApproachController CreateApproach()
        {
            return new OpeningApproachController(
                new[]
                {
                    new RopeBuffChoice("left-1", "right-1"),
                    new RopeBuffChoice("left-2", "right-2"),
                    new RopeBuffChoice("left-3", "right-3")
                },
                new OpeningApproachConfig(
                    10d,
                    new[] { 0.25d, 0.5d, 0.75d }),
                ApproachLane.Left);
        }
    }
}
