using System;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class MovementTests
    {
        // Cells clear of the area each test looks at.
        private static readonly string[] Flanks = { "a1", "a2", "a3", "a4", "a5", "f1", "f2", "f3", "f4", "f5" };
        private static readonly string[] TopRows = { "a7", "b7", "c7", "d7", "e7", "f7", "a8", "b8", "c8", "d8" };
        private static readonly string[] BottomRows = { "a1", "b1", "c1", "d1", "e1", "f1", "a2", "b2", "c2", "d2" };

        private static Cell At(string name) => Cell.Parse(name);

        /// <summary>
        /// A new match with one piece on the given cell, the others parked out of the way
        /// and the ball loose on e6. It is the turn of that piece's team.
        /// </summary>
        private static MatchState Alone(Team team, int slot, string cell, string[] parking)
        {
            MatchState state = MatchState.NewMatch(1);
            state.TurnNumber = team == Team.Home ? 1 : 2;
            Piece subject = state.GetPiece(team, slot);

            int next = 0;
            foreach (Piece piece in state.Pieces.Where(p => p != subject))
                piece.Cell = At(parking[next++]);
            subject.Cell = At(cell);
            state.SetLooseBall(At("e6"));
            return state;
        }

        private static string[] Destinations(MatchState state, Team team, int slot) =>
            Movement.LegalDestinations(state, state.GetPiece(team, slot)).Select(c => c.ToString()).ToArray();

        [Test]
        public void Outfield_FromC4_ReachesTheRectangleOfItsLimits()
        {
            MatchState state = Alone(Team.Home, 1, "c4", Flanks);

            CollectionAssert.AreEquivalent(
                new[] { "b2", "b3", "b4", "b5", "b6", "c2", "c3", "c5", "c6", "d2", "d3", "d4", "d5", "d6" },
                Destinations(state, Team.Home, 1));
        }

        [TestCase("e4")] // one column too far
        [TestCase("c7")] // one row too far
        [TestCase("c4")] // a move must change cell
        public void Outfield_FromC4_BeyondItsLimits_IsIllegal(string destination)
        {
            MatchState state = Alone(Team.Home, 1, "c4", Flanks);

            Assert.IsFalse(new MoveCommand(Team.Home, 1, At(destination)).CanApply(state));
        }

        [Test]
        public void Limits_ComeFromThePiecesStats()
        {
            MatchState state = Alone(Team.Home, 1, "c4", TopRows);
            state.GetPiece(Team.Home, 1).Stats = new PlayerStats(3, 1, 5, 5, 5, 0);

            string[] destinations = Destinations(state, Team.Home, 1);

            CollectionAssert.Contains(destinations, "f5");
            CollectionAssert.DoesNotContain(destinations, "c6");
        }

        [TestCase(Team.Home, "c2", "c1")]
        [TestCase(Team.Away, "c7", "c8")]
        public void Outfield_MayNotEnterAGoalCell(Team team, string from, string goal)
        {
            MatchState state = Alone(team, 1, from, team == Team.Home ? TopRows : BottomRows);

            Assert.IsFalse(new MoveCommand(team, 1, At(goal)).CanApply(state));
        }

        [TestCase("a1")]
        [TestCase("f1")]
        public void Outfield_MayStandOnACorner(string corner)
        {
            MatchState state = Alone(Team.Home, 1, corner == "a1" ? "a2" : "f2", TopRows);

            Assert.IsTrue(new MoveCommand(Team.Home, 1, At(corner)).CanApply(state));
        }

        [Test]
        public void Outfield_MayNotEnterTheOpposingGoalCells()
        {
            MatchState state = Alone(Team.Home, 1, "c7", BottomRows);

            CollectionAssert.AreEquivalent(
                new[] { "b5", "b6", "b7", "c5", "c6", "d5", "d6", "d7" },
                Destinations(state, Team.Home, 1));
        }

        [Test]
        public void HomeKeeper_FromC1_StaysInItsEndRows()
        {
            MatchState state = Alone(Team.Home, 0, "c1", TopRows);

            CollectionAssert.AreEquivalent(
                new[] { "a1", "b1", "d1", "e1", "a2", "b2", "c2", "d2", "e2" },
                Destinations(state, Team.Home, 0));
            Assert.IsFalse(new MoveCommand(Team.Home, 0, At("c3")).CanApply(state));
        }

        [Test]
        public void HomeKeeper_OnRow2_MayNotAdvance()
        {
            MatchState state = Alone(Team.Home, 0, "c2", TopRows);

            Assert.IsFalse(new MoveCommand(Team.Home, 0, At("c3")).CanApply(state));
        }

        [Test]
        public void AwayKeeper_StaysInItsEndRows()
        {
            MatchState state = Alone(Team.Away, 0, "d7", BottomRows);

            CollectionAssert.AreEquivalent(
                new[] { "b7", "c7", "e7", "f7", "b8", "c8", "d8", "e8", "f8" },
                Destinations(state, Team.Away, 0));
        }

        [Test]
        public void OccupiedCells_AreIllegalButCanBeJumped()
        {
            MatchState state = Alone(Team.Home, 1, "c3", TopRows);
            state.GetPiece(Team.Away, 1).Cell = At("c4");

            string[] destinations = Destinations(state, Team.Home, 1);

            CollectionAssert.DoesNotContain(destinations, "c4");
            CollectionAssert.Contains(destinations, "c5");
        }

        [Test]
        public void Apply_MovesThePieceAndLocksIt()
        {
            MatchState state = Alone(Team.Home, 1, "c4", Flanks);
            var command = new MoveCommand(Team.Home, 1, At("d6"));

            MoveResult result = command.Apply(state);

            Piece piece = state.GetPiece(Team.Home, 1);
            Assert.AreEqual(At("d6"), piece.Cell);
            Assert.IsTrue(piece.HasMoved);
            Assert.AreEqual(At("c4"), result.From);
            Assert.AreEqual(At("d6"), result.To);
            Assert.IsFalse(result.PickedUpBall);
            Assert.AreEqual(At("e6"), state.BallCell);
            CollectionAssert.IsEmpty(Movement.LegalDestinations(state, piece));
            Assert.Throws<InvalidOperationException>(
                () => new MoveCommand(Team.Home, 1, At("c5")).Apply(state));
        }

        [Test]
        public void EveryPiece_MayMoveOnceInATurn()
        {
            MatchState state = MatchState.NewMatch(1);

            new MoveCommand(Team.Home, 1, At("b4")).Apply(state);

            Assert.IsTrue(new MoveCommand(Team.Home, 2, At("e4")).CanApply(state));
        }

        [Test]
        public void OtherTeamsPieces_MayNotMove()
        {
            MatchState state = MatchState.NewMatch(1);

            CollectionAssert.IsEmpty(Movement.LegalDestinations(state, state.GetPiece(Team.Away, 1)));
            Assert.IsFalse(new MoveCommand(Team.Away, 1, At("e5")).CanApply(state));
        }

        [Test]
        public void NothingMoves_OnceTheMatchIsOver()
        {
            MatchState state = MatchState.NewMatch(1);
            state.IsMatchOver = true;

            Assert.IsFalse(Movement.CanMove(state, state.GetPiece(Team.Home, 1)));
        }

        [Test]
        public void Carrier_TakesTheBallWithIt()
        {
            MatchState state = MatchState.NewMatch(1);

            MoveResult result = new MoveCommand(Team.Home, 4, At("c5")).Apply(state);

            Assert.AreSame(state.GetPiece(Team.Home, 4), state.BallCarrier);
            Assert.AreEqual(At("c5"), state.BallCell);
            Assert.IsFalse(result.PickedUpBall);
        }

        [Test]
        public void Kicker_MayNotMove_ButTheReceiverStillMay()
        {
            // RULES.md 3.1: c4 passes to c6.
            MatchState state = Alone(Team.Home, 1, "c4", Flanks);
            state.GetPiece(Team.Home, 2).Cell = At("c6");
            state.SetKicker(state.GetPiece(Team.Home, 1));
            state.GiveBall(state.GetPiece(Team.Home, 2));

            CollectionAssert.IsEmpty(Movement.LegalDestinations(state, state.GetPiece(Team.Home, 1)));
            new MoveCommand(Team.Home, 2, At("c7")).Apply(state);
            Assert.AreEqual(At("c7"), state.BallCell);
        }

        [Test]
        public void EndingOnTheLooseBall_PicksItUp()
        {
            MatchState state = Alone(Team.Home, 1, "c3", TopRows);
            state.SetLooseBall(At("c5"));

            MoveResult result = new MoveCommand(Team.Home, 1, At("c5")).Apply(state);

            Assert.IsTrue(result.PickedUpBall);
            Assert.AreSame(state.GetPiece(Team.Home, 1), state.BallCarrier);
            Assert.IsFalse(state.HasKicked);
        }

        [Test]
        public void JumpingTheLooseBall_LeavesIt()
        {
            MatchState state = Alone(Team.Home, 1, "c4", TopRows);
            state.SetLooseBall(At("c5"));

            MoveResult result = new MoveCommand(Team.Home, 1, At("c6")).Apply(state);

            Assert.IsFalse(result.PickedUpBall);
            Assert.IsNull(state.BallCarrier);
            Assert.AreEqual(At("c5"), state.BallCell);
        }

        [Test]
        public void Keeper_PicksUpALooseBallInItsGoal()
        {
            MatchState state = Alone(Team.Home, 0, "c1", TopRows);
            state.SetLooseBall(At("e1"));

            new MoveCommand(Team.Home, 0, At("e1")).Apply(state);

            Assert.AreSame(state.GetPiece(Team.Home, 0), state.BallCarrier);
        }

        [Test]
        public void IllegalMove_ThrowsAndChangesNothing()
        {
            MatchState state = MatchState.NewMatch(1);
            byte[] before = state.ToBytes();

            Assert.Throws<InvalidOperationException>(
                () => new MoveCommand(Team.Home, 1, At("e3")).Apply(state));
            CollectionAssert.AreEqual(before, state.ToBytes());
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void Command_InvalidSlot_Throws(int slot)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MoveCommand(Team.Home, slot, At("a1")));
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            MatchState state = MatchState.NewMatch(1);
            Piece stranger = MatchState.NewMatch(1).GetPiece(Team.Home, 1);

            Assert.Throws<ArgumentOutOfRangeException>(() => new MoveCommand((Team)2, 1, At("a1")));
            Assert.Throws<ArgumentException>(() => Movement.LegalDestinations(state, stranger));
            Assert.Throws<ArgumentNullException>(() => Movement.CanMove(state, null));
            Assert.Throws<ArgumentNullException>(() => new MoveCommand(Team.Home, 1, At("a1")).Apply(null));
        }
    }
}
