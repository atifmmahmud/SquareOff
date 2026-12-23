using System;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>RULES.md 7.3: the surrounded carrier turnover when a team finishes its turn.</summary>
    public class SurroundedTurnoverTests
    {
        private static Cell At(string name) => Cell.Parse(name);

        private static readonly string[] Parking =
        {
            "e1", "f1", "e2", "f2", "e3", "f3", "e7", "f7", "e8", "f8", "f4", "f5"
        };

        private static (Team team, int slot, string cell) P(Team team, int slot, string cell) => (team, slot, cell);

        /// <summary>
        /// Turn 1 (Home to play) with Home's slot 4 carrying the ball on the given cell. Every
        /// piece not listed is parked in columns e and f, away from the action.
        /// </summary>
        private static Match Setup(string carrierCell, params (Team team, int slot, string cell)[] pieces)
        {
            var match = new Match(7);
            MatchState state = match.State;
            state.IsKickoffTurn = false;

            int park = 0;
            foreach (Piece piece in state.Pieces)
            {
                piece.Cell = At(Parking[park++]);
                piece.HasMoved = false;
            }

            state.GetPiece(Team.Home, 4).Cell = At(carrierCell);
            foreach (var (team, slot, cell) in pieces)
                state.GetPiece(team, slot).Cell = At(cell);

            state.GiveBall(state.GetPiece(Team.Home, 4));
            return match;
        }

        private static void SetStrength(Match match, Team team, int slot, int strength)
        {
            Piece piece = match.State.GetPiece(team, slot);
            PlayerStats s = piece.Stats;
            piece.Stats = new PlayerStats(
                s.MaxSideMovement, s.MaxForwardMovement, s.ShotPower, s.KickAccuracy, strength, s.SaveReach);
        }

        private static void SetSaveReach(Match match, Team team, int slot, int saveReach)
        {
            Piece piece = match.State.GetPiece(team, slot);
            PlayerStats s = piece.Stats;
            piece.Stats = new PlayerStats(
                s.MaxSideMovement, s.MaxForwardMovement, s.ShotPower, s.KickAccuracy, s.Strength, saveReach);
        }

        [Test]
        public void RulesExample_BallGoesToLowestByteOnATie()
        {
            // Carrier c5, Away on b6 (31), c6 (32) and d4 (21), all Strength 5.
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("d4")));
            Assert.That(match.State.BallCarrier.Cell.ToByte(), Is.EqualTo(21));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(match.State.TurnNumber, Is.EqualTo(2));
        }

        [Test]
        public void ResultIsSurfacedOnTheMatch()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));

            match.FinishTurn();

            Assert.That(match.LastTurnover.HasValue, Is.True);
            Turnover turnover = match.LastTurnover.Value;
            Assert.That(turnover.From, Is.EqualTo(Team.Home));
            Assert.That(turnover.To, Is.EqualTo(Team.Away));
            Assert.That(turnover.FromCell, Is.EqualTo(At("c5")));
            Assert.That(turnover.FromSlot, Is.EqualTo(4));
            Assert.That(turnover.ToCell, Is.EqualTo(At("d4")));
            Assert.That(turnover.ToSlot, Is.EqualTo(3));
        }

        [Test]
        public void HighestStrengthWinsEvenWithAHigherCellByte()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            SetStrength(match, Team.Away, 2, 9); // c6, byte 32

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("c6")));
        }

        [Test]
        public void StrengthBeatsALowerByteAndTieBreaksAmongTheBest()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            SetStrength(match, Team.Away, 1, 8); // b6, 31
            SetStrength(match, Team.Away, 2, 8); // c6, 32
            SetStrength(match, Team.Away, 3, 7); // d4, 21, weaker

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b6")));
        }

        [Test]
        public void RulesExample_KeeperInItsZoneCountsBySaveReach()
        {
            // Carrier c7, Away keeper c8 (its own zone), Away outfield b6 and d6.
            Match match = Setup("c7", P(Team.Away, 0, "c8"), P(Team.Away, 1, "b6"), P(Team.Away, 2, "d6"));
            SetSaveReach(match, Team.Away, 0, 7);
            SetStrength(match, Team.Away, 0, 1);
            SetStrength(match, Team.Away, 1, 5);
            SetStrength(match, Team.Away, 2, 5);

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(match.State.BallCarrier.IsGoalkeeper, Is.True);
            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("c8")));
        }

        [Test]
        public void KeeperInItsZoneWithLowerSaveReachDoesNotWin()
        {
            Match match = Setup("c7", P(Team.Away, 0, "c8"), P(Team.Away, 1, "b6"), P(Team.Away, 2, "d6"));
            SetSaveReach(match, Team.Away, 0, 4);
            SetStrength(match, Team.Away, 0, 9); // ignored in its zone
            SetStrength(match, Team.Away, 1, 5);
            SetStrength(match, Team.Away, 2, 5);

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b6"))); // 31 beats d6 = 33
        }

        [Test]
        public void KeeperOutsideItsZoneCountsByStrength()
        {
            // Away keeper on c6 is outside its zone (row 8), so Strength 3 loses to Strength 5.
            Match match = Setup("c5", P(Team.Away, 0, "c6"), P(Team.Away, 1, "b6"), P(Team.Away, 2, "d6"));
            SetSaveReach(match, Team.Away, 0, 9);
            SetStrength(match, Team.Away, 0, 3);
            SetStrength(match, Team.Away, 1, 5);
            SetStrength(match, Team.Away, 2, 5);

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b6")));
        }

        [Test]
        public void KeeperOutsideItsZoneWithTopStrengthWins()
        {
            Match match = Setup("c5", P(Team.Away, 0, "c6"), P(Team.Away, 1, "b6"), P(Team.Away, 2, "d6"));
            SetSaveReach(match, Team.Away, 0, 1);
            SetStrength(match, Team.Away, 0, 8);

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("c6")));
        }

        [Test]
        public void KeeperInItsZoneTiedOnSaveReachGoesToLowestByte()
        {
            // Keeper c8 (byte 44) ties outfield b6 (31) and d6 (33) at 5, so b6 wins.
            Match match = Setup("c7", P(Team.Away, 0, "c8"), P(Team.Away, 1, "b6"), P(Team.Away, 2, "d6"));
            SetSaveReach(match, Team.Away, 0, 5);
            SetStrength(match, Team.Away, 1, 5);
            SetStrength(match, Team.Away, 2, 5);

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b6")));
        }

        [Test]
        public void TurnTwentyTurnoverHappensThenHalfTimeResetClearsIt()
        {
            // Turn 20 is Away's. Away's carrier on c5 is surrounded by Home.
            Match match = Setup("a1");
            MatchState state = match.State;
            state.TurnNumber = 20;
            state.GetPiece(Team.Away, 4).Cell = At("c5");
            state.GetPiece(Team.Home, 1).Cell = At("b6");
            state.GetPiece(Team.Home, 2).Cell = At("c6");
            state.GetPiece(Team.Home, 3).Cell = At("d4");
            state.GiveBall(state.GetPiece(Team.Away, 4));
            Assert.That(state.TeamToPlay, Is.EqualTo(Team.Away));

            match.FinishTurn();

            Assert.That(match.LastTurnover.HasValue, Is.True);
            Assert.That(match.LastTurnover.Value.ToCell, Is.EqualTo(At("d4")));
            Assert.That(state.TurnNumber, Is.EqualTo(21));
            Assert.That(state.IsKickoffTurn, Is.True);
            Assert.That(state.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(state.Possession, Is.EqualTo(Team.Away));
            Assert.That(state.BallCarrier.Slot, Is.EqualTo(4));
            Assert.That(state.BallCarrier.Cell, Is.EqualTo(At("d5")));
            Assert.That(state.GetPiece(Team.Home, 3).Cell, Is.Not.EqualTo(At("d4")));
        }

        [Test]
        public void TurnFortyTurnoverHappensButScoreIsUnchanged()
        {
            // Turn 40 is Home's.
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            match.State.TurnNumber = MatchState.TotalTurns;
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Home));
            int home = match.State.HomeScore;
            int away = match.State.AwayScore;

            match.FinishTurn();

            Assert.That(match.LastTurnover.HasValue, Is.True);
            Assert.That(match.State.IsMatchOver, Is.True);
            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("d4")));
            Assert.That(match.State.HomeScore, Is.EqualTo(home));
            Assert.That(match.State.AwayScore, Is.EqualTo(away));
        }

        [Test]
        public void TwoAdjacentOpponentsDoNothing()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "c3"));

            match.FinishTurn();

            Assert.That(match.State.Possession, Is.EqualTo(Team.Home));
            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("c5")));
            Assert.That(match.LastTurnover.HasValue, Is.False);
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Away));
        }

        [Test]
        public void FourAdjacentOpponentsAlsoTurnTheBallOver()
        {
            Match match = Setup("c5",
                P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d6"), P(Team.Away, 4, "b4"));

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b4"))); // byte 19, lowest
        }

        [Test]
        public void TeammatesAndNonAdjacentOpponentsDoNotCount()
        {
            // Two adjacent opponents, a third two cells away and a Home piece beside the carrier.
            Match match = Setup("c5",
                P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "e5"), P(Team.Home, 1, "d4"));

            match.FinishTurn();

            Assert.That(match.State.Possession, Is.EqualTo(Team.Home));
        }

        [Test]
        public void CornerCarrierIsSurroundedByThree()
        {
            Match match = Setup("a4", P(Team.Away, 1, "a5"), P(Team.Away, 2, "b5"), P(Team.Away, 3, "b4"));

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b4"))); // byte 19
        }

        [Test]
        public void ThreeAdjacentCreatedByMovingPiecesStillCounts()
        {
            // Carrier starts on c4 with nobody next to it, then walks into the gap.
            Match match = Setup("c4", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d6"));

            match.Move(new MoveCommand(Team.Home, 4, At("c5")));
            Assert.That(match.State.Possession, Is.EqualTo(Team.Home));
            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("b6"))); // byte 31, lowest of 31/32/33
        }

        [Test]
        public void NotCheckedMidTurn()
        {
            Match match = Setup("c4", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d6"));

            match.Move(new MoveCommand(Team.Home, 4, At("c5")));

            Assert.That(match.State.Possession, Is.EqualTo(Team.Home));
            Assert.That(match.State.TeamToPlay, Is.EqualTo(Team.Home));
        }

        [Test]
        public void CarrierThatMovesOutOfTheNetIsNotTurnedOver()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));

            match.Move(new MoveCommand(Team.Home, 4, At("c3")));
            match.FinishTurn();

            Assert.That(match.State.Possession, Is.EqualTo(Team.Home));
            Assert.That(match.LastTurnover.HasValue, Is.False);
        }

        [Test]
        public void LooseBallIsNeverTurnedOver()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            match.State.SetLooseBall(At("d5"));
            uint hashBefore = match.State.ComputeHash();

            match.FinishTurn();

            Assert.That(match.State.Possession, Is.Null);
            Assert.That(match.State.BallCell, Is.EqualTo(At("d5")));
            Assert.That(match.LastTurnover.HasValue, Is.False);
            Assert.That(hashBefore, Is.Not.EqualTo(match.State.ComputeHash())); // only the turn moved on
        }

        [Test]
        public void OnlyTheCarriersTeamIsChecked()
        {
            // Away carries and is surrounded by Home, but it is Home's turn that ends.
            Match match = Setup("a1");
            match.State.GetPiece(Team.Away, 4).Cell = At("c5");
            match.State.GetPiece(Team.Home, 1).Cell = At("b6");
            match.State.GetPiece(Team.Home, 2).Cell = At("c6");
            match.State.GetPiece(Team.Home, 3).Cell = At("d4");
            match.State.GiveBall(match.State.GetPiece(Team.Away, 4));

            match.FinishTurn();

            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(match.State.BallCarrier.Cell, Is.EqualTo(At("c5")));
            Assert.That(match.LastTurnover.HasValue, Is.False);
        }

        [Test]
        public void NotAppliedOnAGoalTurn()
        {
            // Home carrier on c6 shoots north into c8 while three Away pieces stand beside it.
            Match match = Setup("c6", P(Team.Away, 1, "b6"), P(Team.Away, 2, "d6"), P(Team.Away, 3, "b5"));
            match.State.GetPiece(Team.Away, 0).Cell = At("a8");

            KickResult result = match.Kick(new KickCommand(0, 102));

            Assert.That(result.IsGoal, Is.True);
            Assert.That(match.State.HomeScore, Is.EqualTo(1));
            Assert.That(match.LastTurnover.HasValue, Is.False);
            // Kickoff for Away after the goal: nobody was robbed of the ball.
            Assert.That(match.State.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(match.State.IsKickoffTurn, Is.True);
        }

        [Test]
        public void NotCheckedWhenTheMatchIsOver()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            match.State.TurnNumber = MatchState.TotalTurns;
            match.FinishTurn();
            Assert.That(match.State.IsMatchOver, Is.True);

            uint hash = match.State.ComputeHash();
            Assert.Throws<InvalidOperationException>(() => match.FinishTurn());

            Assert.That(match.State.ComputeHash(), Is.EqualTo(hash));
        }

        [Test]
        public void NoRandomNumberIsUsed()
        {
            Match match = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            uint random = match.State.RandomState;

            match.FinishTurn();

            Assert.That(match.State.RandomState, Is.EqualTo(random));
        }

        [Test]
        public void TheNewHolderIsInTheHash()
        {
            Match turnedOver = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "d4"));
            Match kept = Setup("c5", P(Team.Away, 1, "b6"), P(Team.Away, 2, "c6"), P(Team.Away, 3, "c3"));
            turnedOver.FinishTurn();
            kept.FinishTurn();

            Assert.That(turnedOver.State.ComputeHash(), Is.Not.EqualTo(kept.State.ComputeHash()));
            MatchState copy = MatchState.FromBytes(turnedOver.State.ToBytes());
            Assert.That(copy.BallCarrier.Team, Is.EqualTo(Team.Away));
            Assert.That(copy.ComputeHash(), Is.EqualTo(turnedOver.State.ComputeHash()));
        }

        [Test]
        public void ReplayAndApplyReproduceLiveTurnoverAndHash()
        {
            // Turn 1: Home does nothing. Turn 2: Away closes in on Home's carrier on c4.
            // Turn 3: Home presses Finish Turn and loses the ball.
            var live = new Match(99);
            live.FinishTurn();
            live.Move(new MoveCommand(Team.Away, 2, At("b4")));
            live.Move(new MoveCommand(Team.Away, 1, At("d4")));
            live.Move(new MoveCommand(Team.Away, 3, At("c5")));
            live.FinishTurn();
            Assert.That(live.State.Possession, Is.EqualTo(Team.Home));
            live.FinishTurn();

            Assert.That(live.LastTurnover.HasValue, Is.True);
            Assert.That(live.State.BallCarrier.Cell, Is.EqualTo(At("b4")));
            Assert.That(live.Log.Count, Is.EqualTo(3));

            Match replayed = Match.Replay(99, live.Log);

            Assert.That(replayed.State.ComputeHash(), Is.EqualTo(live.State.ComputeHash()));
            Assert.That(replayed.State.BallCarrier.Cell, Is.EqualTo(At("b4")));
            Assert.That(replayed.LastTurnover.HasValue, Is.True);

            // A different seed only changes the random state, not who took the ball.
            Match other = Match.Replay(5, live.Log);
            Assert.That(other.State.BallCarrier.Cell, Is.EqualTo(At("b4")));
        }
    }
}
