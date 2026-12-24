using System.Linq;
using KickOff.Core;
using KickOff.View;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class PowerBarModelTests
    {
        private static PowerBarModel At(byte shotPower, long heldMicroseconds) => new PowerBarModel(
            shotPower,
            KickPower.PowerAt(heldMicroseconds, shotPower),
            KickPower.BarMicroCells(heldMicroseconds, shotPower));

        // Ceiling = 2 + (ShotPower + 1) / 2.
        [TestCase((byte)1, 3)]
        [TestCase((byte)3, 4)]
        [TestCase((byte)5, 5)]
        [TestCase((byte)7, 6)]
        [TestCase((byte)10, 7)]
        public void BarLengthIsTheCeiling(byte shotPower, int ceiling)
        {
            PowerBarModel bar = At(shotPower, 300000);
            Assert.AreEqual(ceiling, bar.CeilingCells);
            Assert.AreEqual(KickPower.CeilingCells(shotPower), bar.CeilingCells);
            Assert.AreEqual("max " + ceiling, bar.CeilingLabel);
        }

        [TestCase((byte)1, 2)]
        [TestCase((byte)3, 3)]
        [TestCase((byte)5, 4)]
        [TestCase((byte)7, 5)]
        [TestCase((byte)10, 6)]
        public void OneTickBetweenEachPairOfCells(byte shotPower, int ticks)
        {
            PowerBarModel bar = At(shotPower, 300000);
            Assert.AreEqual(ticks, bar.TickCount);
            for (int i = 0; i < ticks; i++)
                Assert.AreEqual(i + 1, bar.TickCell(i));
        }

        [TestCase((byte)1, 2f, 3f)]
        [TestCase((byte)5, 4f, 5f)]
        [TestCase((byte)7, 5f, 6f)]
        [TestCase((byte)10, 6f, 7f)]
        public void TopBandIsTheLastCell(byte shotPower, float start, float end)
        {
            PowerBarModel bar = At(shotPower, 300000);
            Assert.AreEqual(start, bar.TopBandStartCell);
            Assert.AreEqual(end, bar.TopBandEndCell);
            Assert.AreEqual(bar.CeilingCells, bar.TopBandEndCell);
        }

        [Test]
        public void TopBandChangesNothingInTheDistance()
        {
            // Just below and just inside the band: the distance is the Core one, not a bonus.
            var below = new PowerBarModel(10, 200, 5900000);
            var inside = new PowerBarModel(10, 255, 7000000);
            Assert.IsFalse(below.InTopBand);
            Assert.IsTrue(inside.InTopBand);
            Assert.AreEqual(KickPower.DistanceCells(200, 10), below.DistanceCells);
            Assert.AreEqual(KickPower.DistanceCells(255, 10), inside.DistanceCells);
        }

        [Test]
        public void LabelReadsDistanceAndMax()
        {
            var bar = new PowerBarModel(10, 255, 7000000);
            Assert.AreEqual("kick 7 / max 7", bar.Label);
        }

        [TestCase((byte)10, 0L)]
        [TestCase((byte)10, 200000L)]
        [TestCase((byte)10, 400000L)]
        [TestCase((byte)10, 1000000L)]
        [TestCase((byte)10, 1500000L)]
        [TestCase((byte)10, 2000000L)]
        [TestCase((byte)3, 700000L)]
        [TestCase((byte)1, 900000L)]
        [TestCase((byte)5, 2600000L)]
        public void DistanceReadoutIsTheCoreDistance(byte shotPower, long held)
        {
            PowerBarModel bar = At(shotPower, held);
            byte power = KickPower.PowerAt(held, shotPower);
            Assert.AreEqual(KickPower.DistanceCells(power, shotPower), bar.DistanceCells);
        }

        [Test]
        public void TapReadsTwoCells()
        {
            Assert.AreEqual(KickPower.TapCells, At(10, 0).DistanceCells);
        }

        [Test]
        public void FillFallsOnTheWayDown()
        {
            // Ceiling 3: up to 3 cells, then back down.
            long held = KickPower.TapWindowMicroseconds + 400000; // 2 + 2 = 4 cells wraps past 3 to 2.
            PowerBarModel bar = At(1, held);
            Assert.AreEqual(2f, bar.FillCells, 0.001f);
            Assert.Less(bar.FillFraction, 1f);
            Assert.AreEqual(KickPower.DistanceCells(KickPower.PowerAt(held, 1), 1), bar.DistanceCells);
        }

        [Test]
        public void HighShotPowerHasALongerBarAndMoreTicksThanLow()
        {
            PowerBarModel high = At(10, 300000);
            PowerBarModel low = At(1, 300000);
            Assert.Greater(high.CeilingCells, low.CeilingCells);
            Assert.Greater(high.TickCount, low.TickCount);
            Assert.AreEqual(
                Enumerable.Range(1, 6).Select(i => (float)i), Enumerable.Range(0, high.TickCount).Select(high.TickCell));
        }
    }
}
