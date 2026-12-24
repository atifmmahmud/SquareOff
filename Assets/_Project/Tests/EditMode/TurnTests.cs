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
            int logged = match.Log.Count;
            KickIfAble(match);
            if (match.Log.Count != logged)
                return; // a goal ended the turn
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

            // A carrier that moved, or a piece that took the ball while moving, may kick now.
            KickIfAble(match);
            if (match.Log.Count == logged)
                match.FinishTurn();
        }

        // The first legal kick from a direction picked by the turn number, on two turns in three.
        private static void KickIfAble(Match match)
        {
            int turn = match.State.TurnNumber;
            if (turn % 3 == 0)
                return;

            for (int i = 0; i < 256; i++)
            {
                var kick = new KickCommand((byte)(turn * 37 + i), (byte)(turn * 91));
                if (kick.CanApply(match.State))
                {
                    match.Kick(kick);
                    return;
                }
            }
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
            Assert.That(match.Log.Count(turn => turn.Kick.HasValue), Is.GreaterThan(5));
            Assert.That(replay.State.ComputeHash(), Is.EqualTo(match.State.ComputeHash()));
            // Another seed rolls other contests: the log either stops being legal (a goal turn
            // that no longer scores leaves a later kick illegal) or ends in another state.
            try
            {
                Assert.That(Match.Replay(seed + 1, match.Log).State.ComputeHash(),
                    Is.Not.EqualTo(match.State.ComputeHash()));
            }
            catch (InvalidOperationException)
            {
            }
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

        [TestCase(0)]
        [TestCase(1)]
        public void FinishTurnLogsTheKickAndItsPlaceAmongTheMoves(int movesBeforeKick)
        {
            var match = new Match(1);
            if (movesBeforeKick == 1)
                match.Move(Home(1, "b4"));
            match.Kick(new KickCommand(0, 0));
            if (movesBeforeKick == 0)
                match.Move(Home(1, "b4"));

            Assert.That(match.TurnKick, Is.Not.Null);
            TurnBatch turn = match.FinishTurn();

            Assert.That(turn.Kick.Value.Direction, Is.Zero);
            Assert.That(turn.MovesBeforeKick, Is.EqualTo(movesBeforeKick));
            Assert.That(match.TurnKick, Is.Null);

            var remote = new Match(1);
            remote.Apply(turn);
            Assert.That(remote.State.ToBytes(), Is.EqualTo(match.State.ToBytes()));
            Assert.That(match.FinishTurn().Kick, Is.Null);
        }

        // c4 to c5, then a tap north to the piece on c7. Kicked from c4 it would stop on c6.
        [Test]
        public void ABatchAppliesTheKickAtItsPlace()
        {
            var match = new Match(1);

            match.Apply(new TurnBatch(new[] { Home(4, "c5") }, new KickCommand(0, 0), 1));

            Assert.That(match.State.BallCarrier, Is.SameAs(match.State.GetPiece(Team.Away, 4)));
            Assert.That(match.Log[0].Kick, Is.Not.Null);
        }

        [Test]
        public void ABatchWithAnIllegalKickChangesNothing()
        {
            var match = new Match(1);
            uint before = match.State.ComputeHash();
            // c4 to c6, then north into the Away goal on the kickoff turn.
            var turn = new TurnBatch(new[] { Home(4, "c6") }, new KickCommand(0, 0), 1);

            Assert.Throws<InvalidOperationException>(() => match.Apply(turn));

            Assert.That(match.State.ComputeHash(), Is.EqualTo(before));
            Assert.That(match.Log, Is.Empty);
        }

        [Test]
        public void ABatchCannotArriveAfterAKick()
        {
            var match = new Match(1);
            match.Kick(new KickCommand(0, 0));

            Assert.Throws<InvalidOperationException>(() => match.Apply(Turn()));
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
