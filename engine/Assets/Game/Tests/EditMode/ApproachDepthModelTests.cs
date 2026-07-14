using System;
using GuardBridge.Core.Approach;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class ApproachDepthModelTests
    {
        [TestCase(0d, 0.38d)]
        [TestCase(1d, 1d)]
        public void VisualScale_HasApprovedEndpoints(double depth, double expected)
        {
            Assert.That(
                ApproachDepthModel.GetVisualScale(depth),
                Is.EqualTo(expected).Within(0.000001d));
        }

        [Test]
        public void VisualScale_GrowsContinuouslyFromFarToNear()
        {
            var far = ApproachDepthModel.GetVisualScale(0.1d);
            var middle = ApproachDepthModel.GetVisualScale(0.5d);
            var near = ApproachDepthModel.GetVisualScale(0.9d);

            Assert.That(middle, Is.GreaterThan(far));
            Assert.That(near, Is.GreaterThan(middle));
        }

        [Test]
        public void ValleyFog_RevealsOnlyBetweenFiftyFiveAndNinetyPercent()
        {
            Assert.That(ApproachDepthModel.GetValleyFogAlpha(0.54d), Is.EqualTo(1d));
            Assert.That(ApproachDepthModel.GetValleyFogAlpha(0.55d), Is.EqualTo(1d));
            Assert.That(
                ApproachDepthModel.GetValleyFogAlpha(0.725d),
                Is.EqualTo(0.5d).Within(0.000001d));
            Assert.That(ApproachDepthModel.GetValleyFogAlpha(0.90d), Is.EqualTo(0d));
            Assert.That(ApproachDepthModel.GetValleyFogAlpha(1d), Is.EqualTo(0d));
        }

        [Test]
        public void NearCloudMovesFasterThanMiddleAndFarClouds()
        {
            var far = Math.Abs(
                ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Far, 2d));
            var middle = Math.Abs(
                ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Middle, 2d));
            var near = Math.Abs(
                ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Near, 2d));

            Assert.That(near, Is.GreaterThan(middle));
            Assert.That(middle, Is.GreaterThan(far));
        }

        [Test]
        public void Model_RejectsInvalidDepthAndTime()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ApproachDepthModel.GetVisualScale(-0.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ApproachDepthModel.GetValleyFogAlpha(1.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ApproachDepthModel.GetCloudOffset(CloudDepthLayer.Near, -0.01d));
        }
    }
}

