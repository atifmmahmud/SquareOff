using System;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class AimingTests
    {
        private MatchState _state;

        [SetUp]
        public void SetUp() => _state = MatchState.NewMatch(1);

        private Piece Carrier => _state.GetPiece(Team.Home, 4);

        [Test]
        public void TheCarrierOfTheTeamToPlayMayAimBeforeAndAfterMoving()
        {
            Assert.That(Aiming.CanAim(_state, Carrier), Is.True);

            new MoveCommand(Team.Home, 4, Cell.Parse("c6")).Apply(_state);

            Assert.That(Aiming.CanAim(_state, Carrier), Is.True);
        }

        [Test]
        public void NoAimingWithoutTheBallOrOnTheOtherTeamsTurn()
        {
            Assert.That(Aiming.CanAim(_state, _state.GetPiece(Team.Home, 1)), Is.False);

            _state.GiveBall(_state.GetPiece(Team.Away, 4));

            Assert.That(Aiming.CanAim(_state, _state.GetPiece(Team.Away, 4)), Is.False);
        }

        [Test]
        public void NoAimingOnceTheTeamHasKicked()
        {
            _state.SetKicker(_state.GetPiece(Team.Home, 1));

            Assert.That(Aiming.CanAim(_state, Carrier), Is.False);
        }

        [Test]
        public void NoAimingOnceTheMatchIsOver()
        {
            _state.IsMatchOver = true;

            Assert.That(Aiming.CanAim(_state, Carrier), Is.False);
        }

        [Test]
        public void CanAimRejectsNulls()
        {
            Assert.Throws<ArgumentNullException>(() => Aiming.CanAim(null, Carrier));
            Assert.Throws<ArgumentNullException>(() => Aiming.CanAim(_state, null));
        }

        [TestCase(1, 1200)]
        [TestCase(5, 2000)]
        [TestCase(10, 3000)]
        public void HigherKickAccuracyTurnsMoreSlowly(int accuracy, int milliseconds)
        {
            Assert.That(Aiming.PeriodMilliseconds((byte)accuracy), Is.EqualTo(milliseconds));
        }

        [TestCase(0, 0)]
        [TestCase(500000, 64)]
        [TestCase(1000000, 128)]
        [TestCase(1500000, 192)]
        [TestCase(1999999, 255)]
        [TestCase(2000000, 0)]
        public void TheDirectionGoesOnceRoundClockwise(long microseconds, int direction)
        {
            Assert.That(Aiming.DirectionAt(microseconds, 5), Is.EqualTo(direction));
        }

        [Test]
        public void AFullCircleReachesEveryByte()
        {
            var seen = new bool[256];
            for (long time = 0; time < 3000000; time += 1000)
                seen[Aiming.DirectionAt(time, 10)] = true;

            Assert.That(seen, Has.All.True);
        }

        [Test]
        public void BadStatsAndTimesThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Aiming.PeriodMilliseconds(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Aiming.PeriodMilliseconds(11));
            Assert.Throws<ArgumentOutOfRangeException>(() => Aiming.DirectionAt(-1, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AimSpin(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AimSpin(5).Advance(-1));
        }

        [Test]
        public void ALockedSpinStaysAndCarriesOnFromThereWhenUnlocked()
        {
            var spin = new AimSpin(5);
            spin.Advance(500000);
            spin.Lock();
            spin.Advance(700000);

            Assert.That(spin.IsLocked, Is.True);
            Assert.That(spin.Direction, Is.EqualTo(64));

            spin.Unlock();
            spin.Advance(500000);
            Assert.That(spin.Direction, Is.EqualTo(128));
        }

        [Test]
        public void SmallStepsAddUpAndHugeOnesWrap()
        {
            var spin = new AimSpin(5);
            for (int i = 0; i < 30; i++)
                spin.Advance(16667);
            Assert.That(spin.Direction, Is.EqualTo(64));

            spin.Advance(long.MaxValue);
            Assert.That(spin.Direction, Is.EqualTo(Aiming.DirectionAt(500010 + long.MaxValue % 2000000, 5)));
        }
    }
}
