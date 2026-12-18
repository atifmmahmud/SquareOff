using System;
using System.Collections.Generic;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class TurnTests
    {
        private static Cell At(string name) => Cell.Parse(name);

        private static MoveCommand Home(int slot, string destination) =>
            new MoveCommand(Team.Home, slot, At(destination));

        private static TurnBatch Turn(params MoveCommand[] moves) => new TurnBatch(moves);

        // Every piece of the team to play that can, moves to a cell picked by the turn number.
        private static void PlayTurn(Match match)
        {
            MatchState state = match.State;
            for (int slot = 0; slot < MatchState.PiecesPerTeam; slot++)
            {
                Piece piece = state.GetPiece(state.TeamToPlay, slot);
                IReadOnlyList<Cell> cells = Movement.LegalDestinations(state, piece);
                if (cells.Count > 0)
                {
                    int pick = (state.TurnNumber * 7 + slot * 3) % cells.Count;
                    match.Move(new MoveCommand(piece.Team, slot, cells[pick]));
                }
            }

            match.FinishTurn();
        }

        [TestCase(1u)]
        [TestCase(0xDEADBEEFu)]
        public void ReplayingAWholeMatchGivesTheSameHash(uint seed)
        {
            var match = new Match(seed);
            while (!match.State.IsMatchOver)
                PlayTurn(match);

            Match replay = Match.Replay(seed, match.Log);

            Assert.That(match.Log.Count, Is.EqualTo(MatchState.TotalTurns));
            Assert.That(match.Log.Sum(turn => turn.Moves.Count), Is.GreaterThan(MatchState.TotalTurns));
            Assert.That(replay.Log.Count, Is.EqualTo(match.Log.Count));
            Assert.That(replay.State.ComputeHash(), Is.EqualTo(match.State.ComputeHash()));
            Assert.That(Match.Replay(seed + 1, match.Log).State.ComputeHash(),
                Is.Not.EqualTo(match.State.ComputeHash()));
        }

        [Test]
        public void ApplyingABatchIsTheSameAsPlayingItsMoves()
        {
            var local = new Match(1);
            local.Move(Home(4, "c6"));
            local.Move(Home(1, "b4"));
            TurnBatch turn = local.FinishTurn();

            var remote = new Match(1);
            remote.Apply(turn);

            Assert.That(turn.Moves, Is.EqualTo(new[] { Home(4, "c6"), Home(1, "b4") }));
            Assert.That(turn.Kick, Is.Null);
            Assert.That(remote.State.ToBytes(), Is.EqualTo(local.State.ToBytes()));
        }

        [Test]
        public void FinishTurnPassesPlay()
        {
            var match = new Match(1);
            match.Move(Home(1, "b4"));

            match.FinishTurn();

            Assert.That(match.State.TurnNumber, Is.EqualTo(2));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(match.State.IsKickoffTurn, Is.False);
            Assert.That(match.State.Pieces.Any(piece => piece.HasMoved), Is.False);
            Assert.That(match.State.HasKicked, Is.False);
        }

        [Test]
        public void ATurnWithNoActionsIsLegal()
        {
            var match = new Match(1);

            TurnBatch turn = match.FinishTurn();

            Assert.That(turn.Moves, Is.Empty);
            Assert.That(match.Log, Is.EqualTo(new[] { turn }));
            Assert.That(match.State.TurnNumber, Is.EqualTo(2));
        }

        [Test]
        public void TheMatchIsOverAfterTheLastTurn()
        {
            var match = new Match(1);
            for (int i = 1; i < MatchState.TotalTurns; i++)
                match.FinishTurn();
            Assert.That(match.State.IsMatchOver, Is.False);

            match.FinishTurn();

            Assert.That(match.State.IsMatchOver, Is.True);
            Assert.That(match.State.TurnNumber, Is.EqualTo(MatchState.TotalTurns));
            Assert.That(MatchState.FromBytes(match.State.ToBytes()).IsMatchOver, Is.True);
            Assert.Throws<InvalidOperationException>(() => match.FinishTurn());
            Assert.Throws<InvalidOperationException>(() => match.Apply(Turn()));
            Assert.That(match.Log.Count, Is.EqualTo(MatchState.TotalTurns));
        }

        [Test]
        public void AnIllegalMoveIsNotLogged()
        {
            var match = new Match(1);
            match.Move(Home(1, "b4"));

            Assert.Throws<InvalidOperationException>(() => match.Move(Home(1, "b5")));

            Assert.That(match.FinishTurn().Moves.Count, Is.EqualTo(1));
        }

        [Test]
        public void ABatchWithAnIllegalMoveChangesNothing()
        {
            var match = new Match(1);
            uint before = match.State.ComputeHash();

            // The first move is legal; the second moves the same piece again.
            Assert.Throws<InvalidOperationException>(
                () => match.Apply(Turn(Home(1, "b4"), Home(1, "b5"))));
            Assert.Throws<InvalidOperationException>(
                () => match.Apply(Turn(new MoveCommand(Team.Away, 1, At("e5")))));

            Assert.That(match.State.ComputeHash(), Is.EqualTo(before));
            Assert.That(match.Log, Is.Empty);
        }

        [Test]
        public void ABatchCannotArriveDuringATurn()
        {
            var match = new Match(1);
            match.Move(Home(1, "b4"));
            uint before = match.State.ComputeHash();

            Assert.Throws<InvalidOperationException>(() => match.Apply(Turn()));

            Assert.That(match.State.ComputeHash(), Is.EqualTo(before));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void ABatchKeepsTheKickAndItsPlaceAmongTheMoves(int movesBeforeKick)
        {
            var turn = new TurnBatch(new[] { Home(1, "b4") }, new KickCommand(64, 255), movesBeforeKick);

            Assert.That(turn.Kick.Value.Direction, Is.EqualTo(64));
            Assert.That(turn.Kick.Value.Power, Is.EqualTo(255));
            Assert.That(turn.MovesBeforeKick, Is.EqualTo(movesBeforeKick));
        }

        // Until KO-018 resolves kicks, a turn with one is refused whole.
        [Test]
        public void ABatchWithAKickChangesNothingYet()
        {
            var match = new Match(1);
            uint before = match.State.ComputeHash();
            var turn = new TurnBatch(new[] { Home(1, "b4") }, new KickCommand(0, 0), 1);

            Assert.Throws<NotSupportedException>(() => match.Apply(turn));

            Assert.That(match.State.ComputeHash(), Is.EqualTo(before));
            Assert.That(match.Log, Is.Empty);
        }

        [Test]
        public void ABatchCopiesItsMoves()
        {
            var moves = new List<MoveCommand> { Home(1, "b4") };
            var turn = new TurnBatch(moves);

            moves.Clear();

            Assert.That(turn.Moves.Count, Is.EqualTo(1));
        }

        [Test]
        public void InvalidBatchesThrow()
        {
            MoveCommand[] six = Enumerable.Repeat(Home(1, "b4"), MatchState.PiecesPerTeam + 1).ToArray();

            Assert.Throws<ArgumentNullException>(() => new TurnBatch(null));
            Assert.Throws<ArgumentException>(() => new TurnBatch(six));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new TurnBatch(new MoveCommand[0], new KickCommand(0, 0), 1));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new TurnBatch(new MoveCommand[0], new KickCommand(0, 0), -1));
            Assert.Throws<ArgumentNullException>(() => new Match(1).Apply(null));
            Assert.Throws<ArgumentNullException>(() => Match.Replay(1, null));
        }
    }
}
