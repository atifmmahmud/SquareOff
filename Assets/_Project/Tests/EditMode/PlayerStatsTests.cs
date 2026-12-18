using System;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class PlayerStatsTests
    {
        [Test]
        public void Defaults_MatchTheRules()
        {
            Assert.AreEqual(new PlayerStats(1, 2, 5, 5, 5, 0), PlayerStats.DefaultOutfield);
            Assert.AreEqual(new PlayerStats(2, 1, 7, 3, 5, 7), PlayerStats.DefaultGoalkeeper);
        }

        [TestCase(1, 1, 1, 1, 1, 0)]
        [TestCase(3, 3, 10, 10, 10, 10)]
        public void Boundaries_AreAccepted(int side, int forward, int power, int accuracy, int strength, int save)
        {
            Assert.DoesNotThrow(() => new PlayerStats(side, forward, power, accuracy, strength, save));
        }

        [TestCase(0, 1, 1, 1, 1, 0)]
        [TestCase(4, 1, 1, 1, 1, 0)]
        [TestCase(1, 0, 1, 1, 1, 0)]
        [TestCase(1, 4, 1, 1, 1, 0)]
        [TestCase(1, 1, 0, 1, 1, 0)]
        [TestCase(1, 1, 11, 1, 1, 0)]
        [TestCase(1, 1, 1, 0, 1, 0)]
        [TestCase(1, 1, 1, 11, 1, 0)]
        [TestCase(1, 1, 1, 1, 0, 0)]
        [TestCase(1, 1, 1, 1, 11, 0)]
        [TestCase(1, 1, 1, 1, 1, -1)]
        [TestCase(1, 1, 1, 1, 1, 11)]
        public void OutOfRange_Throws(int side, int forward, int power, int accuracy, int strength, int save)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new PlayerStats(side, forward, power, accuracy, strength, save));
        }
    }
}
