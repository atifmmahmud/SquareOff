using System;
using System.Collections.Generic;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>RULES.md 6, with 3.1, 3.3 and 8.3, mostly by their examples.</summary>
    public class KickTests
    {
        private Match _match;
        private MatchState _state;

        [SetUp]
        public void SetUp()
        {
            _match = new Match(1);
            _state = _match.State;
            _state.IsKickoffTurn = false;
            // A fixed random state that loses every contest the tests do not choose to win.
            _state.RandomState = Seeds.Losing();
            // Off c7, so that the examples' cells up the c column are free.
            Put(Team.Away, 4, "a6");
        }

        private static Cell At(string name) => Cell.Parse(name);

        private Piece Put(Team team, int slot, string cell)
        {
            Piece piece = _state.GetPiece(team, slot);
            _state.PlacePiece(piece, At(cell));
            return piece;
        }

        private Piece Carrier(string cell)
        {
            Piece piece = Put(Team.Home, 4, cell);
            _state.GiveBall(piece);
            return piece;
        }

        // The power byte that sends an outfield piece (ceiling 5) this far.
        private static KickCommand Kick(int direction, int cells) =>
            new KickCommand((byte)direction, (byte)(cells * 51));

        private static string Names(IEnumerable<Cell> cells) => string.Join(" ", cells);

        [TestCase("c4", 0, 3, "c5 c6 c7")]
        [TestCase("b4", 32, 3, "c5 d6 e7")]
        [TestCase("c4", 13, 3, "c5 d6 d7")]
        [TestCase("c4", 128, 3, "c3 c2 c1")]
        [TestCase("c4", 192, 2, "b4 a4")]
        [TestCase("d5", 64, 4, "e5 f5")]
        [TestCase("f4", 64, 2, "")]
        [TestCase("c8", 0, 1, "")]
        public void ThePathFollowsTheRules(string from, int direction, int distance, string path)
        {
            Assert.That(Names(KickPath.Cells(At(from), (byte)direction, distance)), Is.EqualTo(path));
        }

        [Test]
        public void EveryDirectionRoundsWellAwayFromAHalf()
        {
            for (int b = 0; b < 256; b++)
            {
                double angle = b * Math.PI / 128.0;
                foreach (double value in new[] { 1000.0 * Math.Sin(angle), 1000.0 * Math.Cos(angle) })
                {
                    double fraction = Math.Abs(value) - Math.Floor(Math.Abs(value));
                    Assert.That(Math.Abs(fraction - 0.5), Is.GreaterThan(0.01), $"byte {b}");
                }
            }
        }

        [Test]
        public void APathNeedsADistance()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => KickPath.Cells(At("c4"), 0, 0));
        }

        [Test]
        public void AnEmptyLandingCellLeavesTheBallLoose()
        {
            Piece kicker = Carrier("c4");

            KickResult result = _match.Kick(Kick(64, 2));

            Assert.That(result.From, Is.EqualTo(At("c4")));
            Assert.That(Names(result.Path), Is.EqualTo("d4 e4"));
            Assert.That(result.To, Is.EqualTo(At("e4")));
            Assert.That(_state.BallCarrier, Is.Null);
            Assert.That(_state.BallCell, Is.EqualTo(At("e4")));
            Assert.That(_state.Kicker, Is.SameAs(kicker));
        }

        [TestCase(Team.Home)]
        [TestCase(Team.Away)]
        public void APieceOnTheLandingCellTakesTheBall(Team team)
        {
            Carrier("c4");
            Piece receiver = Put(team, 2, "c6");

            _match.Kick(Kick(0, 2));

            Assert.That(_state.BallCarrier, Is.SameAs(receiver));
        }

        // The Away piece on c6 intercepts at 5 v 5 only if the roll says so, and SetUp loses it.
        [Test]
        public void TheBallPassesPiecesOnTheWay()
        {
            Carrier("c4");
            Put(Team.Home, 1, "c5");
            Put(Team.Away, 2, "c6");

            _match.Kick(Kick(0, 3));

            Assert.That(_state.BallCarrier, Is.Null);
            Assert.That(_state.BallCell, Is.EqualTo(At("c7")));
        }

        [Test]
        public void OutOfBoundsStopsInTheLastCellInside()
        {
            Carrier("d5");

            _match.Kick(Kick(64, 4));

            Assert.That(_state.BallCell, Is.EqualTo(At("f5")));
        }

        [Test]
        public void TheKickersOwnKeeperTakesABackPassIntoItsGoal()
        {
            Carrier("c3");

            _match.Kick(Kick(128, 2));

            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 0)));
        }

        // The save at c7 is lost (SetUp). A goal scores and ends the turn (RULES.md 9.3).
        [TestCase("c6", 0, "c8")]
        [TestCase("a8", 64, "b8")]
        public void AGoalCellEndsTheKickScoresAndRestartsPlay(string from, int direction, string end)
        {
            Carrier(from);

            KickResult result = _match.Kick(Kick(direction, 5));

            Assert.That(result.To, Is.EqualTo(At(end)));
            Assert.That(result.IsGoal, Is.True);
            Assert.That(result.IsLoose, Is.False);
            Assert.That(_state.HomeScore, Is.EqualTo(1));
            Assert.That(_state.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Away, 4)));
        }

        [Test]
        public void AKeeperOnTheGoalCellThatLostItsSaveStillConcedes()
        {
            Put(Team.Away, 0, "c8");
            Carrier("c6");

            KickResult result = _match.Kick(Kick(0, 5));

            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
            Assert.That(result.Holder, Is.Null);
            Assert.That(_state.HomeScore, Is.EqualTo(1));
        }

        [Test]
        public void AKickWithNoFirstCellIsIllegalAndNotUsed()
        {
            Carrier("f4");
            uint before = _state.ComputeHash();

            Assert.That(Kick(64, 1).CanApply(_state), Is.False);
            Assert.Throws<InvalidOperationException>(() => _match.Kick(Kick(64, 1)));

            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
            Assert.That(_match.TurnKick, Is.Null);
            Assert.That(Kick(0, 1).CanApply(_state), Is.True);
        }

        // RULES.md 8.3.
        [TestCase(2, false)]
        [TestCase(1, true)]
        public void NoKickOnAKickoffTurnReachesTheOpposingGoal(int distance, bool legal)
        {
            _state.IsKickoffTurn = true;
            Carrier("c6");

            Assert.That(Kick(0, distance).CanApply(_state), Is.EqualTo(legal));
        }

        [Test]
        public void TheKickoffRestrictionLeavesTheKickersOwnGoalAlone()
        {
            _state.IsKickoffTurn = true;
            Carrier("c3");

            Assert.That(Kick(128, 2).CanApply(_state), Is.True);
        }

        [Test]
        public void ThereIsNoKickWithoutTheBall()
        {
            _state.SetLooseBall(At("a3"));
            Assert.That(Kick(0, 1).CanApply(_state), Is.False);

            _state.GiveBall(_state.GetPiece(Team.Away, 4));
            Assert.That(Kick(128, 1).CanApply(_state), Is.False);
            Assert.Throws<ArgumentNullException>(() => Kick(0, 1).CanApply(null));
        }

        // RULES.md 3.1: the c4 piece is fixed, the receiver may dribble on but not kick.
        [Test]
        public void AfterAPassTheKickerIsFixedAndTheReceiverMayOnlyMove()
        {
            Piece kicker = Carrier("c4");
            Piece receiver = Put(Team.Home, 1, "c6");

            _match.Kick(Kick(0, 2));

            Assert.That(Movement.CanMove(_state, kicker), Is.False);
            _match.Move(new MoveCommand(Team.Home, 1, At("c7")));
            Assert.That(_state.BallCarrier, Is.SameAs(receiver));
            Assert.That(Kick(64, 1).CanApply(_state), Is.False);
            Assert.That(Aiming.CanAim(_state, receiver), Is.False);
        }

        [Test]
        public void ACarrierMayMoveThenKick()
        {
            Piece kicker = Carrier("c4");
            _match.Move(new MoveCommand(Team.Home, 4, At("c5")));

            _match.Kick(Kick(64, 1));

            Assert.That(_state.Kicker, Is.SameAs(kicker));
            Assert.That(_state.BallCell, Is.EqualTo(At("d5")));
        }

        // RULES.md 3.3.
        [Test]
        public void APieceThatMovesOntoAKickedBallTakesItButCannotKickAgain()
        {
            Carrier("c4");
            _match.Kick(Kick(0, 1));

            _match.Move(new MoveCommand(Team.Home, 3, At("c5")));

            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 3)));
            Assert.That(Kick(64, 1).CanApply(_state), Is.False);
        }

        [Test]
        public void TheDistanceComesFromTheKickersShotPower()
        {
            _state.GiveBall(_state.GetPiece(Team.Home, 0));

            KickResult result = _match.Kick(new KickCommand(0, 255));

            Assert.That(result.Path.Count, Is.EqualTo(6));
        }
    }
}
