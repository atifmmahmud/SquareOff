using System;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class KickPowerTests
    {
        [TestCase(1, 3)]
        [TestCase(5, 5)]
        [TestCase(7, 6)]
        [TestCase(10, 7)]
        public void TheCeilingComesFromShotPower(int shotPower, int cells)
        {
            Assert.That(KickPower.CeilingCells((byte)shotPower), Is.EqualTo(cells));
        }

        // The RULES.md 5.2 examples, with C = 5.
        [TestCase(0, 0, 2)]
        [TestCase(600000, 204, 4)]
        [TestCase(800000, 255, 5)]
        [TestCase(1600000, 51, 1)]
        public void TheRulesExamples(long held, int power, int distance)
        {
            Assert.That(KickPower.PowerAt(held, 5), Is.EqualTo(power));
            Assert.That(KickPower.DistanceCells((byte)power, 5), Is.EqualTo(distance));
        }

        [Test]
        public void TheTapWindowEndsAtTwoTenthsOfASecond()
        {
            Assert.That(KickPower.PowerAt(199999, 5), Is.Zero);
            // 255 * 2 / 5 = 102
            Assert.That(KickPower.PowerAt(200000, 5), Is.EqualTo(102));
            Assert.That(KickPower.DistanceCells(102, 5), Is.EqualTo(KickPower.TapCells));
        }

        [TestCase(0, 2000000)]
        [TestCase(200000, 2000000)]
        [TestCase(800000, 5000000)]
        [TestCase(1000000, 4000000)]
        [TestCase(1800000, 0)]
        [TestCase(2000000, 1000000)]
        [TestCase(2800000, 5000000)]
        public void TheBarRisesFallsToZeroAndRepeats(long held, long microCells)
        {
            Assert.That(KickPower.BarMicroCells(held, 5), Is.EqualTo(microCells));
        }

        [Test]
        public void AnEmptyBarStillKicksOneCell()
        {
            Assert.That(KickPower.PowerAt(1800000, 5), Is.EqualTo(1));
            Assert.That(KickPower.DistanceCells(1, 5), Is.EqualTo(1));
        }

        [Test]
        public void EveryShotPowerReachesItsCeilingAndNoFurther()
        {
            for (byte shotPower = 1; shotPower <= 10; shotPower++)
            {
                int ceiling = KickPower.CeilingCells(shotPower);
                long atTop = KickPower.TapWindowMicroseconds + (ceiling - 2) * 200000L;

                Assert.That(KickPower.PowerAt(atTop, shotPower), Is.EqualTo(255));
                Assert.That(KickPower.DistanceCells(255, shotPower), Is.EqualTo(ceiling));
                Assert.That(KickPower.BarMicroCells(long.MaxValue, shotPower),
                    Is.InRange(0L, ceiling * KickPower.MicroCellsPerCell));
            }
        }

        [Test]
        public void ChargeAddsUpItsFrames()
        {
            var charge = new PowerCharge(5);
            for (int i = 0; i < 11; i++)
                charge.Advance(16667);
            Assert.That(charge.IsCharging, Is.False);
            Assert.That(charge.Power, Is.Zero);

            charge.Advance(600000 - 11 * 16667);

            Assert.That(charge.IsCharging, Is.True);
            Assert.That(charge.Power, Is.EqualTo(204));
            Assert.That(charge.CeilingCells, Is.EqualTo(5));

            charge.Advance(long.MaxValue);
            Assert.That(charge.IsCharging, Is.True);
        }

        [Test]
        public void BadStatsAndTimesThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => KickPower.CeilingCells(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => KickPower.CeilingCells(11));
            Assert.Throws<ArgumentOutOfRangeException>(() => KickPower.BarMicroCells(-1, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => KickPower.PowerAt(-1, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => KickPower.DistanceCells(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PowerCharge(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PowerCharge(5).Advance(-1));
        }
    }
}
