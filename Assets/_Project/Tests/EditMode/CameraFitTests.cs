using System;
using KickOff.View;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class CameraFitTests
    {
        // Wide screens are limited by the pitch's height, 9:16 by its width.
        [TestCase(16f / 9f, 4.2f)]
        [TestCase(4f / 3f, 4.2f)]
        [TestCase(9f / 16f, 3.2f * 16f / 9f)]
        public void SizeFitsThePitchAtTheSupportedShapes(float aspect, float expected)
        {
            float size = CameraFit.OrthographicSize(aspect);

            Assert.That(size, Is.EqualTo(expected).Within(1e-4f));
            Assert.That(size * 2f, Is.GreaterThanOrEqualTo(BoardLayout.Height));
            Assert.That(size * 2f * aspect, Is.GreaterThanOrEqualTo(BoardLayout.Width));
        }

        [Test]
        public void BothLimitsMeetAtTheShapeOfThePitchWithItsMargin()
        {
            Assert.That(CameraFit.OrthographicSize(3.2f / 4.2f), Is.EqualTo(4.2f).Within(1e-4f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ImpossibleAspectThrows(float aspect)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CameraFit.OrthographicSize(aspect));
        }
    }
}
