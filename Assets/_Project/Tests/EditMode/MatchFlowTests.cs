using System;
using System.Collections.Generic;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>RULES.md 8 (kickoff) and 9 (match): goals, halves, full time and the result.</summary>
    public class MatchFlowTests
    {
        private static Cell At(string name) => Cell.Parse(name);

        private static string[] Positions(MatchState state, Team team) =>
            Enumerable.Range(0, 5).Select(slot => state.GetPiece(team, slot).Cell.ToString()).ToArray();

        // The power byte that sends an outfield piece (ceiling 5) this far.
        private static KickCommand Kick(int direction, int cells) =>
            new KickCommand((byte)direction, (byte)(cells * 51));

        /// <summary>
        /// A match on this turn, as if the turn before had ended: the team to play has the
        /// ball on its kickoff cells, but it is not a kickoff turn and both keepers stand in
        /// the corners, out of the way of a shot.
        /// </summary>
        private static Match At(int turn, uint seed = 1)
        {
            var match = new Match(seed);
            match.State.TurnNumber = turn;
            match.State.ResetToKickoff();
            match.State.IsKickoffTurn = false;
            match.State.PlacePiece(match.State.GetPiece(Team.Home, 0), At("a1"));
            match.State.PlacePiece(match.State.GetPiece(Team.Away, 0), At("a8"));
            return match;
        }

        private static Piece Carrier(Match match, string cell)
        {
            Piece piece = match.State.BallCarrier;
            Piece occupant = match.State.PieceAt(At(cell));
            if (occupant != null && occupant != piece)
            {
                foreach (string free in new[] { "a4", "a5", "f4", "f5" })
                {
                    if (match.State.PieceAt(At(free)) == null)
                    {
                        match.State.PlacePiece(occupant, At(free));
                        break;
                    }
                }
            }

            match.State.PlacePiece(piece, At(cell));
            return piece;
        }

        // Home from c6 north scores at c8; Away from c3 south scores at c1.
        private static KickResult HomeScores(Match match)
        {
            Carrier(match, "c6");
            return match.Kick(Kick(0, 2));
        }

        private static KickResult AwayScores(Match match)
        {
            Carrier(match, "c3");
            return match.Kick(Kick(128, 2));
        }

        private static void FinishTurns(Match match, int count)
        {
            for (int i = 0; i < count; i++)
                match.FinishTurn();
        }

        // 6.3 and 9.3: goals.

        [Test]
        public void AGoalScoresForTheAttackingTeam_Home()
        {
            Match match = At(7);

            KickResult result = HomeScores(match);

            Assert.That(result.IsGoal, Is.True);
            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
            Assert.That(match.State.HomeScore, Is.EqualTo(1));
            Assert.That(match.State.AwayScore, Is.EqualTo(0));
        }

        [Test]
        public void AGoalScoresForTheAttackingTeam_Away()
        {
            Match match = At(8);

            KickResult result = AwayScores(match);

            Assert.That(result.GoalFor, Is.EqualTo(Team.Away));
            Assert.That(match.State.AwayScore, Is.EqualTo(1));
            Assert.That(match.State.HomeScore, Is.EqualTo(0));
        }

        [Test]
        public void HomeOwnGoalCountsForAway()
        {
            Match match = At(7);

            // Home on c3 kicks south into c1 with its keeper in the corner.
            KickResult result = AwayScores(match);

            Assert.That(match.State.HomeScore, Is.EqualTo(0));
            Assert.That(match.State.AwayScore, Is.EqualTo(1));
            Assert.That(result.GoalFor, Is.EqualTo(Team.Away));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
        }

        [Test]
        public void AwayOwnGoalCountsForHome()
        {
            Match match = At(8);

            HomeScores(match);

            Assert.That(match.State.HomeScore, Is.EqualTo(1));
            Assert.That(match.State.AwayScore, Is.EqualTo(0));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Home));
        }

        [Test]
        public void ABackPassToTheOwnKeeperIsNotAGoal()
        {
            Match match = At(7);
            Piece keeper = match.State.GetPiece(Team.Home, 0);
            match.State.PlacePiece(keeper, At("c1"));
            Carrier(match, "c3");

            KickResult result = match.Kick(Kick(128, 2));

            Assert.That(result.IsGoal, Is.False);
            Assert.That(result.Holder, Is.SameAs(keeper));
            Assert.That(match.State.AwayScore, Is.EqualTo(0));
            Assert.That(match.State.BallCarrier, Is.SameAs(keeper));
            Assert.That(match.State.TurnNumber, Is.EqualTo(7));
            Assert.That(match.Log, Is.Empty);
        }

        [Test]
        public void ACornerBallAlongTheGoalLineIsAGoal()
        {
            // RULES.md 9.3: a carrier on a8 kicks east into b8, a Home goal.
            Match match = At(7);
            match.State.PlacePiece(match.State.GetPiece(Team.Away, 0), At("f8"));
            Carrier(match, "a8");

            KickResult result = match.Kick(Kick(64, 1));

            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
            Assert.That(match.State.HomeScore, Is.EqualTo(1));
        }

        [Test]
        public void AKeeperInsideTheGoalWithTheBallConcedesNothing()
        {
            // 9.3: moving with the ball, even in the goal cells, never scores.
            Match match = At(7);
            Piece keeper = match.State.GetPiece(Team.Home, 0);
            match.State.PlacePiece(keeper, At("c1"));
            match.State.GiveBall(keeper);

            match.Move(new MoveCommand(Team.Home, 0, At("d1")));
            match.FinishTurn();

            Assert.That(match.State.AwayScore, Is.EqualTo(0));
            Assert.That(match.State.HomeScore, Is.EqualTo(0));
        }

        [Test]
        public void AGoalEndsTheTurnAtOnceAndLogsIt()
        {
            Match match = At(7);
            match.Move(new MoveCommand(Team.Home, 1, At("b4")));
            Carrier(match, "c6");

            match.Kick(Kick(0, 2));

            Assert.That(match.Log.Count, Is.EqualTo(1));
            TurnBatch turn = match.Log[0];
            Assert.That(turn.Moves.Count, Is.EqualTo(1));
            Assert.That(turn.Kick.HasValue, Is.True);
            Assert.That(turn.MovesBeforeKick, Is.EqualTo(1));
            Assert.That(match.State.TurnNumber, Is.EqualTo(8));
            Assert.That(match.TurnKick, Is.Null);
        }

        [Test]
        public void MovesAfterAGoalAreForfeited()
        {
            // A batch that moves after its goal kick is refused whole.
            Match match = At(7);
            Carrier(match, "c6");
            uint before = match.State.ComputeHash();
            var turn = new TurnBatch(
                new[] { new MoveCommand(Team.Home, 1, At("b4")) }, Kick(0, 2), 0);

            Assert.Throws<InvalidOperationException>(() => match.Apply(turn));

            Assert.That(match.State.ComputeHash(), Is.EqualTo(before));
            Assert.That(match.Log, Is.Empty);
        }

        [Test]
        public void ABatchEndingInAGoalAppliesLikeLocalPlay()
        {
            Match local = At(7);
            Carrier(local, "c6");
            Match remote = At(7);
            Carrier(remote, "c6");
            var turn = new TurnBatch(
                new[] { new MoveCommand(Team.Home, 1, At("b4")) }, Kick(0, 2), 1);

            remote.Apply(turn);
            local.Move(turn.Moves[0]);
            local.Kick(turn.Kick.Value);

            Assert.That(remote.State.HomeScore, Is.EqualTo(1));
            Assert.That(remote.State.ToBytes(), Is.EqualTo(local.State.ToBytes()));
            Assert.That(remote.Log.Count, Is.EqualTo(1));
        }

        // 8.1 and 8.2: the kickoff after a goal.

        [Test]
        public void AfterAGoalTheOtherTeamKicksOffFromTheKickoffPositions()
        {
            // RULES.md 8.1: Home scores on turn 7, Away takes turn 8.
            Match match = At(7);
            match.Move(new MoveCommand(Team.Home, 1, At("b4")));

            HomeScores(match);

            MatchState state = match.State;
            Assert.That(state.TurnNumber, Is.EqualTo(8));
            Assert.That(state.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(state.IsKickoffTurn, Is.True);
            Assert.That(Positions(state, Team.Away), Is.EqualTo(new[] { "d8", "e6", "b6", "c6", "d5" }));
            Assert.That(Positions(state, Team.Home), Is.EqualTo(new[] { "c1", "b3", "e3", "c2", "d2" }));
            Assert.That(state.BallCarrier, Is.SameAs(state.GetPiece(Team.Away, 4)));
            Assert.That(state.BallCell, Is.EqualTo(At("d5")));
            Assert.That(state.HasKicked, Is.False);
            Assert.That(state.Pieces.Any(piece => piece.HasMoved), Is.False);
        }

        [Test]
        public void AfterAnAwayGoalHomeKicksOff()
        {
            Match match = At(8);

            AwayScores(match);

            MatchState state = match.State;
            Assert.That(state.TurnNumber, Is.EqualTo(9));
            Assert.That(state.TeamToPlay, Is.EqualTo(Team.Home));
            Assert.That(Positions(state, Team.Home), Is.EqualTo(new[] { "c1", "b3", "e3", "d3", "c4" }));
            Assert.That(Positions(state, Team.Away), Is.EqualTo(new[] { "d8", "e6", "b6", "d7", "c7" }));
            Assert.That(state.BallCell, Is.EqualTo(At("c4")));
        }

        [Test]
        public void AKickoffTurnAfterAGoalForbidsAGoalKick()
        {
            // 8.3: on turn 8 the kickoff team may not shoot into a goal cell.
            Match match = At(7);
            HomeScores(match);
            Piece carrier = match.State.BallCarrier;
            match.State.PlacePiece(carrier, At("c3"));

            Assert.That(Kick(128, 2).CanApply(match.State), Is.False);
            Assert.That(Kick(128, 1).CanApply(match.State), Is.True);
        }

        [Test]
        public void ANormalTurnEndLeavesPiecesWhereTheyAre()
        {
            Match match = At(7);
            match.Move(new MoveCommand(Team.Home, 1, At("b4")));

            match.FinishTurn();

            Assert.That(match.State.GetPiece(Team.Home, 1).Cell, Is.EqualTo(At("b4")));
            Assert.That(match.State.IsKickoffTurn, Is.False);
        }

        // 9.1 and 9.2: halves.

        [Test]
        public void TurnCounterAndHalfFollowTheTurns()
        {
            var match = new Match(1);

            Assert.That(match.State.Half, Is.EqualTo(1));
            Assert.That(match.State.TurnInHalf, Is.EqualTo(1));
            FinishTurns(match, 19);
            Assert.That(match.State.TurnNumber, Is.EqualTo(20));
            Assert.That(match.State.Half, Is.EqualTo(1));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
            // "Half 1, turn 10 of 10" for Away on match turn 20.
            Assert.That(match.State.TurnInHalf, Is.EqualTo(10));

            match.FinishTurn();

            Assert.That(match.State.TurnNumber, Is.EqualTo(21));
            Assert.That(match.State.Half, Is.EqualTo(2));
            Assert.That(match.State.TurnInHalf, Is.EqualTo(1));
        }

        [Test]
        public void HalfTimeGivesAwayTurns20And21()
        {
            var match = new Match(1);
            FinishTurns(match, 19);
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));

            match.FinishTurn();

            Assert.That(match.State.TurnNumber, Is.EqualTo(21));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(match.State.IsKickoffTurn, Is.True);
        }

        [Test]
        public void HalfTimeResetsEverythingButTheScoreAndRandomState()
        {
            Match match = At(19);
            HomeScores(match);   // turn 19, Home scores; turn 20 is Away's kickoff
            match.Move(new MoveCommand(Team.Away, 1, At("e5")));
            uint random = match.State.RandomState;
            int home = match.State.HomeScore;

            match.FinishTurn();

            MatchState state = match.State;
            Assert.That(state.TurnNumber, Is.EqualTo(21));
            Assert.That(state.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(Positions(state, Team.Away), Is.EqualTo(new[] { "d8", "e6", "b6", "c6", "d5" }));
            Assert.That(Positions(state, Team.Home), Is.EqualTo(new[] { "c1", "b3", "e3", "c2", "d2" }));
            Assert.That(state.BallCell, Is.EqualTo(At("d5")));
            Assert.That(state.IsKickoffTurn, Is.True);
            Assert.That(state.HomeScore, Is.EqualTo(home));
            Assert.That(state.RandomState, Is.EqualTo(random));
            Assert.That(state.IsMatchOver, Is.False);
        }

        [Test]
        public void AwayKicksOffTheSecondHalfWhoeverScoredLast()
        {
            // Home scores on turn 19 and Away plays 20 and 21: Away kicks off both times.
            Match match = At(19);
            HomeScores(match);
            Assert.That(match.State.TurnNumber, Is.EqualTo(20));
            Assert.That(match.State.IsKickoffTurn, Is.True);

            match.FinishTurn();

            Assert.That(match.State.TurnNumber, Is.EqualTo(21));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
        }

        [Test]
        public void AGoalOnTurn20CountsThenHalfTimeStarts()
        {
            Match match = At(20);

            AwayScores(match);

            Assert.That(match.State.AwayScore, Is.EqualTo(1));
            Assert.That(match.State.TurnNumber, Is.EqualTo(21));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(match.State.IsKickoffTurn, Is.True);
            Assert.That(match.State.BallCell, Is.EqualTo(At("d5")));
            Assert.That(match.State.IsMatchOver, Is.False);
        }

        [Test]
        public void AnOwnGoalOnTurn20StillLeavesAwayKickingOff()
        {
            Match match = At(20);

            HomeScores(match); // Away is playing and shoots into its own end... c6 north is Away's goal

            Assert.That(match.State.HomeScore, Is.EqualTo(1));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
        }

        [Test]
        public void TheSecondHalfAlternatesAwayThenHome()
        {
            var match = new Match(1);
            FinishTurns(match, 20);

            var teams = new List<Team>();
            for (int i = 0; i < 4; i++)
            {
                teams.Add(match.State.TeamToPlay);
                match.FinishTurn();
            }

            Assert.That(teams, Is.EqualTo(new[] { Team.Away, Team.Home, Team.Away, Team.Home }));
        }

        // 9.4: full time and the result.

        [Test]
        public void TheResultIsNullWhileTheMatchIsOn()
        {
            var match = new Match(1);
            match.State.HomeScore = 3;

            Assert.That(match.State.Result, Is.Null);
            Assert.That(match.State.Winner, Is.Null);
        }

        [TestCase(2, 1, MatchResult.HomeWin)]
        [TestCase(1, 2, MatchResult.AwayWin)]
        [TestCase(2, 2, MatchResult.Draw)]
        [TestCase(0, 0, MatchResult.Draw)]
        public void FullTimeGivesTheResult(int home, int away, MatchResult expected)
        {
            Match match = At(40);
            match.State.HomeScore = home;
            match.State.AwayScore = away;

            match.FinishTurn();

            Assert.That(match.State.IsMatchOver, Is.True);
            Assert.That(match.State.Result, Is.EqualTo(expected));
            Assert.That(match.State.TurnNumber, Is.EqualTo(40));
            Team? winner = expected == MatchResult.HomeWin ? Team.Home
                : expected == MatchResult.AwayWin ? Team.Away : (Team?)null;
            Assert.That(match.State.Winner, Is.EqualTo(winner));
        }

        [Test]
        public void ADrawHasNoExtraTime()
        {
            Match match = At(40);
            match.State.HomeScore = 2;
            match.State.AwayScore = 2;

            match.FinishTurn();

            Assert.That(match.State.IsMatchOver, Is.True);
            Assert.That(match.State.TurnNumber, Is.EqualTo(40));
            Assert.Throws<InvalidOperationException>(() => match.FinishTurn());
        }

        [Test]
        public void AGoalOnTheLastTurnCountsAndEndsTheMatch()
        {
            Match match = At(40);

            HomeScores(match);

            Assert.That(match.State.IsMatchOver, Is.True);
            Assert.That(match.State.HomeScore, Is.EqualTo(1));
            Assert.That(match.State.Result, Is.EqualTo(MatchResult.HomeWin));
            Assert.That(match.State.TurnNumber, Is.EqualTo(40));
            Assert.That(match.Log.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnOwnGoalOnTheLastTurnDecidesTheMatchForTheOpponent()
        {
            Match match = At(40);

            AwayScores(match); // Home on turn 40 kicks into its own end

            Assert.That(match.State.Result, Is.EqualTo(MatchResult.AwayWin));
            Assert.That(match.State.Winner, Is.EqualTo(Team.Away));
        }

        [Test]
        public void ALateEqualiserGivesADraw()
        {
            Match match = At(39);
            match.State.AwayScore = 0;
            match.State.HomeScore = 1;
            AwayScores(match);          // turn 39 is Away's: 1-1
            Assert.That(match.State.IsMatchOver, Is.False);
            Assert.That(match.State.TurnNumber, Is.EqualTo(40));

            match.FinishTurn();

            Assert.That(match.State.Result, Is.EqualTo(MatchResult.Draw));
        }

        // After the end.

        [Test]
        public void NothingIsAcceptedOnceTheMatchIsOver()
        {
            Match match = At(40);
            match.State.GiveBall(match.State.GetPiece(Team.Home, 4));
            match.FinishTurn();
            uint hash = match.State.ComputeHash();
            int logged = match.Log.Count;
            var move = new MoveCommand(Team.Home, 1, At("b4"));
            KickCommand kick = Kick(0, 1);

            Assert.That(move.CanApply(match.State), Is.False);
            Assert.That(kick.CanApply(match.State), Is.False);
            Assert.Throws<InvalidOperationException>(() => match.Move(move));
            Assert.Throws<InvalidOperationException>(() => match.Kick(kick));
            Assert.Throws<InvalidOperationException>(() => match.FinishTurn());
            Assert.Throws<InvalidOperationException>(
                () => match.Apply(new TurnBatch(new[] { move })));
            Assert.Throws<InvalidOperationException>(
                () => match.Apply(new TurnBatch(new MoveCommand[0], kick, 0)));

            Assert.That(match.State.ComputeHash(), Is.EqualTo(hash));
            Assert.That(match.Log.Count, Is.EqualTo(logged));
        }

        // Determinism.

        [Test]
        public void ScoreAndResultAreInTheHashAndSurviveSerialisation()
        {
            Match a = At(40);
            Match b = At(40);
            a.State.HomeScore = 2;
            b.State.HomeScore = 2;
            a.State.AwayScore = 1;
            b.State.AwayScore = 3;
            a.FinishTurn();
            b.FinishTurn();

            Assert.That(a.State.ComputeHash(), Is.Not.EqualTo(b.State.ComputeHash()));
            MatchState copy = MatchState.FromBytes(a.State.ToBytes());
            Assert.That(copy.Result, Is.EqualTo(MatchResult.HomeWin));
            Assert.That(copy.ComputeHash(), Is.EqualTo(a.State.ComputeHash()));
        }

        [Test]
        public void AGoalChangesTheHashAndATurnCountsOnce()
        {
            Match scored = At(7);
            Match quiet = At(7);

            HomeScores(scored);
            quiet.FinishTurn();

            Assert.That(scored.State.ComputeHash(), Is.Not.EqualTo(quiet.State.ComputeHash()));
            Assert.That(scored.State.TurnNumber, Is.EqualTo(quiet.State.TurnNumber));
        }

        // A bot that plays on and shoots whenever it finds a goal, own goals included.
        private static void PlayBotTurn(Match match)
        {
            MatchState state = match.State;
            Team team = state.TeamToPlay;
            int logged = match.Log.Count;

            for (int slot = MatchState.PiecesPerTeam - 1; slot >= 1; slot--)
            {
                Piece piece = state.GetPiece(team, slot);
                IReadOnlyList<Cell> options = Movement.LegalDestinations(state, piece);
                if (options.Count == 0)
                    continue;

                Cell best = options[0];
                foreach (Cell cell in options)
                {
                    int gain = team == Team.Home ? cell.Row - best.Row : best.Row - cell.Row;
                    if (gain > 0)
                        best = cell;
                }

                match.Move(new MoveCommand(team, slot, best));
            }

            for (int direction = 0; direction < 256; direction += 2)
            {
                var kick = new KickCommand((byte)direction, 255);
                if (!kick.CanApply(state))
                    continue;
                if (!new Match(state.Clone()).Kick(kick).IsGoal)
                    continue;

                match.Kick(kick);
                return;
            }

            if (match.Log.Count == logged)
                match.FinishTurn();
        }

        [TestCase(1u)]
        [TestCase(7u)]
        [TestCase(0xDEADBEEFu)]
        public void ReplayingAMatchWithGoalsGivesTheSameFinalHashAndResult(uint seed)
        {
            var match = new Match(seed);
            while (!match.State.IsMatchOver)
                PlayBotTurn(match);

            Match replay = Match.Replay(seed, match.Log);

            Assert.That(match.Log.Count, Is.EqualTo(MatchState.TotalTurns));
            Assert.That(match.State.HomeScore + match.State.AwayScore, Is.GreaterThan(0));
            Assert.That(match.State.Result, Is.Not.Null);
            Assert.That(replay.State.IsMatchOver, Is.True);
            Assert.That(replay.State.HomeScore, Is.EqualTo(match.State.HomeScore));
            Assert.That(replay.State.AwayScore, Is.EqualTo(match.State.AwayScore));
            Assert.That(replay.State.Result, Is.EqualTo(match.State.Result));
            Assert.That(replay.State.ComputeHash(), Is.EqualTo(match.State.ComputeHash()));
            Assert.That(replay.State.ToBytes(), Is.EqualTo(match.State.ToBytes()));
        }
    }
}
