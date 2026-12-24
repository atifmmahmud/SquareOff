using System.Collections.Generic;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>Finds seeds with a known first roll, so a test can choose to win or lose a contest.</summary>
    internal static class Seeds
    {
        public static int FirstRoll(uint seed, int a, int b) => (int)(Contests.Next(seed) % (uint)(a + b));

        /// <summary>The lowest seed whose first roll against these odds wins (or loses) for the taker.</summary>
        public static uint For(int a, int b, bool win)
        {
            for (uint seed = 1; ; seed++)
            {
                if ((FirstRoll(seed, a, b) < a) == win)
                    return seed;
            }
        }

        /// <summary>
        /// The lowest seed whose first three rolls lose every common contest (5 v 5, 7 v 5 and
        /// 7 v 7) for the taker, so a test that does not care about contests never sees one won.
        /// </summary>
        public static uint Losing()
        {
            for (uint seed = 1; ; seed++)
            {
                uint x = seed;
                bool loses = true;
                for (int i = 0; i < 3 && loses; i++)
                {
                    x = Contests.Next(x);
                    loses = x % 10 >= 5 && x % 12 >= 7 && x % 14 >= 7;
                }

                if (loses)
                    return seed;
            }
        }
    }

    /// <summary>RULES.md 4.2, 6.3, 7.1, 7.2 and 7.4 by their examples, with fixed seeds.</summary>
    public class ContestTests
    {
        private Match _match;
        private MatchState _state;

        [SetUp]
        public void SetUp()
        {
            _match = new Match(1);
            _state = _match.State;
            _state.IsKickoffTurn = false;

            // Park the outfield out of the way, down the f column: Home on rows 1 to 4, Away on rows 5 to 8.
            for (int slot = 1; slot <= 4; slot++)
            {
                Put(Team.Home, slot, "f" + slot);
                Put(Team.Away, slot, "f" + (slot + 4));
            }
        }

        private static Cell At(string name) => Cell.Parse(name);

        private Piece Put(Team team, int slot, string cell)
        {
            Piece piece = _state.GetPiece(team, slot);
            _state.PlacePiece(piece, At(cell));
            return piece;
        }

        private Piece Carrier(Team team, int slot, string cell)
        {
            Piece piece = Put(team, slot, cell);
            _state.GiveBall(piece);
            return piece;
        }

        private static KickCommand Kick(int direction, int cells) =>
            new KickCommand((byte)direction, (byte)(cells * 51));

        private void Seed(int a, int b, bool win) => _state.RandomState = Seeds.For(a, b, win);

        // The generator

        [Test]
        public void TheGeneratorIsXorshift32()
        {
            // 1 ^ (1 << 13) = 8193; >> 17 changes nothing; 8193 ^ (8193 << 5) = 270369.
            Assert.That(Contests.Next(1), Is.EqualTo(270369u));
            Assert.That(Contests.Next(0), Is.EqualTo(270369u));
            Assert.That(MatchState.NewMatch(0).RandomState, Is.EqualTo(1u));
        }

        [Test]
        public void TheGeneratorNeverReachesZero()
        {
            uint x = 0xDEADBEEF;
            for (int i = 0; i < 10000; i++)
            {
                x = Contests.Next(x);
                Assert.That(x, Is.Not.EqualTo(0u));
            }
        }

        [Test]
        public void SevenAgainstFiveSavesOnRollsZeroToSix()
        {
            Carrier(Team.Home, 4, "d5");
            Put(Team.Away, 0, "d7");
            var rolls = new HashSet<int>();

            for (uint seed = 1; seed <= 400; seed++)
            {
                MatchState state = _state.Clone();
                state.RandomState = seed;
                KickResult result = new KickCommand(0, 153).Apply(state);
                ContestResult save = result.Contests.Single();

                Assert.That(save.Kind, Is.EqualTo(ContestKind.Save));
                Assert.That(save.TakerStat, Is.EqualTo(7));
                Assert.That(save.DefenderStat, Is.EqualTo(5));
                Assert.That(save.Roll, Is.EqualTo(Seeds.FirstRoll(seed, 7, 5)));
                Assert.That(save.Roll, Is.InRange(0, 11));
                Assert.That(save.TakerWon, Is.EqualTo(save.Roll <= 6));
                rolls.Add(save.Roll);
            }

            Assert.That(rolls.Count, Is.EqualTo(12), "every roll 0 to 11 turns up");
        }

        [Test]
        public void ASeedGivesAKnownWinAndAKnownLossForTheSameOdds()
        {
            uint win = Seeds.For(5, 5, true);
            uint loss = Seeds.For(5, 5, false);

            Assert.That(Seeds.FirstRoll(win, 5, 5), Is.LessThan(5));
            Assert.That(Seeds.FirstRoll(loss, 5, 5), Is.GreaterThanOrEqualTo(5));
            Assert.That(Tackle(win).TakerWon, Is.True);
            Assert.That(Tackle(loss).TakerWon, Is.False);
        }

        private ContestResult Tackle(uint seed)
        {
            Carrier(Team.Away, 4, "d5");
            Put(Team.Home, 1, "b4");
            MatchState state = _state.Clone();
            state.RandomState = seed;
            return new Match(state).Move(new MoveCommand(Team.Home, 1, At("c4"))).Tackle.Value;
        }

        [Test]
        public void EachContestUsesOneRollAndTheStateIsNeverReset()
        {
            Carrier(Team.Away, 4, "d5");
            Put(Team.Home, 1, "b4");
            _state.RandomState = 12345;

            _match.Move(new MoveCommand(Team.Home, 1, At("c4")));

            Assert.That(_state.RandomState, Is.EqualTo(Contests.Next(12345)));
        }

        // RULES.md 4.2.

        [TestCase(Team.Home, "c2", 7)]
        [TestCase(Team.Home, "a2", 5)]
        [TestCase(Team.Home, "e1", 7)]
        [TestCase(Team.Away, "d7", 7)]
        [TestCase(Team.Away, "a8", 5)]
        public void AKeeperUsesSaveReachOnlyInItsOwnGoalZone(Team team, string cell, int stat)
        {
            Put(team, 0, cell);

            Assert.That(Contests.StatOf(_state.GetPiece(team, 0)), Is.EqualTo(stat));
        }

        [Test]
        public void OutfieldPiecesAlwaysUseStrength()
        {
            Assert.That(Contests.StatOf(Put(Team.Home, 1, "c2")), Is.EqualTo(5));
        }

        // RULES.md 7.1.

        [Test]
        public void ATacklerThatWinsTakesTheBallAndNobodyMoves()
        {
            Piece carrier = Carrier(Team.Away, 4, "d5");
            Piece tackler = Put(Team.Home, 1, "b4");
            Seed(5, 5, true);

            MoveResult result = _match.Move(new MoveCommand(Team.Home, 1, At("c4")));

            ContestResult tackle = result.Tackle.Value;
            Assert.That(tackle.Kind, Is.EqualTo(ContestKind.Tackle));
            Assert.That(tackle.TakerStat, Is.EqualTo(5));
            Assert.That(tackle.DefenderStat, Is.EqualTo(5));
            Assert.That(tackle.TakerPercent, Is.EqualTo(50));
            Assert.That(result.WonBallByTackle, Is.True);
            Assert.That(_state.BallCarrier, Is.SameAs(tackler));
            Assert.That(tackler.Cell, Is.EqualTo(At("c4")));
            Assert.That(carrier.Cell, Is.EqualTo(At("d5")));
        }

        [Test]
        public void AWinningTacklerMayKickIfItsTeamHasNotKicked()
        {
            Carrier(Team.Away, 4, "d5");
            Piece tackler = Put(Team.Home, 1, "b4");
            Seed(5, 5, true);
            _match.Move(new MoveCommand(Team.Home, 1, At("c4")));

            Assert.That(Aiming.CanAim(_state, tackler), Is.True);
            _match.Kick(Kick(0, 1));
            Assert.That(_state.Kicker, Is.SameAs(tackler));
            Assert.That(Movement.CanMove(_state, tackler), Is.False);
        }

        [Test]
        public void AWinningTacklerCannotKickIfItsTeamAlreadyKicked()
        {
            Carrier(Team.Home, 4, "c4");
            Put(Team.Away, 3, "c6");
            Put(Team.Home, 1, "b3");
            _match.Kick(Kick(0, 2));
            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Away, 3)));
            Seed(5, 5, true);

            MoveResult result = _match.Move(new MoveCommand(Team.Home, 1, At("b5")));

            Assert.That(result.WonBallByTackle, Is.True);
            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 1)));
            Assert.That(Aiming.CanAim(_state, _state.BallCarrier), Is.False);
        }

        [Test]
        public void ATacklerThatLosesLeavesTheBallWhereItWas()
        {
            Piece carrier = Carrier(Team.Away, 4, "d5");
            Piece tackler = Put(Team.Home, 1, "b4");
            Seed(5, 5, false);

            MoveResult result = _match.Move(new MoveCommand(Team.Home, 1, At("c4")));

            Assert.That(result.Tackle.Value.TakerWon, Is.False);
            Assert.That(result.WonBallByTackle, Is.False);
            Assert.That(_state.BallCarrier, Is.SameAs(carrier));
            Assert.That(tackler.Cell, Is.EqualTo(At("c4")));
            Assert.That(tackler.HasMoved, Is.True);
        }

        [Test]
        public void EachAdjacentMoveGetsOneTackleSoSeveralPiecesCanTryInATurn()
        {
            Carrier(Team.Away, 4, "d5");
            Put(Team.Home, 1, "b4");
            Put(Team.Home, 2, "e3");
            _state.RandomState = Seeds.For(5, 5, false);
            MoveResult first = _match.Move(new MoveCommand(Team.Home, 1, At("c4")));
            // Pick a seed state for the second try that wins.
            _state.RandomState = Seeds.For(5, 5, true);
            MoveResult second = _match.Move(new MoveCommand(Team.Home, 2, At("e4")));

            Assert.That(first.Tackle.HasValue && !first.Tackle.Value.TakerWon, Is.True);
            Assert.That(second.WonBallByTackle, Is.True);
            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 2)));
        }

        [Test]
        public void ACarrierMovingNextToOpponentsTriggersNothing()
        {
            Carrier(Team.Home, 4, "c4");
            Put(Team.Away, 1, "d6");
            uint before = _state.RandomState;

            MoveResult result = _match.Move(new MoveCommand(Team.Home, 4, At("c5")));

            Assert.That(result.Tackle.HasValue, Is.False);
            Assert.That(_state.RandomState, Is.EqualTo(before));
            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 4)));
        }

        [Test]
        public void ADistantMoveAndATeammatesMoveTriggerNothing()
        {
            Carrier(Team.Home, 4, "d5");
            Put(Team.Home, 1, "b3");
            Put(Team.Home, 2, "b5");
            uint before = _state.RandomState;

            Assert.That(_match.Move(new MoveCommand(Team.Home, 1, At("c4"))).Tackle.HasValue, Is.False);
            Assert.That(_state.RandomState, Is.EqualTo(before));

            Put(Team.Away, 1, "b6");
            Assert.That(_match.Move(new MoveCommand(Team.Home, 2, At("a4"))).Tackle.HasValue, Is.False);
        }

        [Test]
        public void AMoveNextToALooseBallTacklesNobody()
        {
            _state.SetLooseBall(At("c5"));
            Put(Team.Home, 1, "b3");
            uint before = _state.RandomState;

            MoveResult result = _match.Move(new MoveCommand(Team.Home, 1, At("b4")));

            Assert.That(result.Tackle.HasValue, Is.False);
            Assert.That(_state.BallCarrier, Is.Null);
            Assert.That(_state.RandomState, Is.EqualTo(before));
        }

        [Test]
        public void AMoveOntoTheLooseBallPicksItUpWithNoContest()
        {
            _state.SetLooseBall(At("c5"));
            Piece mover = Put(Team.Home, 1, "c3");
            Put(Team.Away, 1, "d5");
            uint before = _state.RandomState;

            MoveResult result = _match.Move(new MoveCommand(Team.Home, 1, At("c5")));

            Assert.That(result.PickedUpBall, Is.True);
            Assert.That(result.Tackle.HasValue, Is.False);
            Assert.That(_state.BallCarrier, Is.SameAs(mover));
            Assert.That(_state.RandomState, Is.EqualTo(before));
        }

        [Test]
        public void JumpingOverTheLooseBallDoesNotPickItUp()
        {
            _state.SetLooseBall(At("c5"));
            Put(Team.Home, 1, "c4");

            _match.Move(new MoveCommand(Team.Home, 1, At("c6")));

            Assert.That(_state.BallCarrier, Is.Null);
            Assert.That(_state.BallCell, Is.EqualTo(At("c5")));
        }

        [Test]
        public void ATackleOnAKeeperInItsZoneIsAgainstSaveReach()
        {
            Carrier(Team.Away, 0, "c7");
            Put(Team.Home, 2, "b4");

            ContestResult inZone = _match.Move(new MoveCommand(Team.Home, 2, At("b6"))).Tackle.Value;

            Assert.That(inZone.DefenderStat, Is.EqualTo(7));
            Assert.That(inZone.DefenderTeam, Is.EqualTo(Team.Away));
            Assert.That(inZone.DefenderSlot, Is.EqualTo(0));
        }

        [Test]
        public void ATackleOnAKeeperOutsideItsZoneIsAgainstStrength()
        {
            Carrier(Team.Away, 0, "a7");
            Put(Team.Home, 2, "a4");

            ContestResult outside = _match.Move(new MoveCommand(Team.Home, 2, At("a6"))).Tackle.Value;

            Assert.That(outside.DefenderStat, Is.EqualTo(5));
        }

        [Test]
        public void AKeeperTacklesWithSaveReachInItsZone()
        {
            Carrier(Team.Away, 4, "d3");
            Put(Team.Home, 0, "d1");

            ContestResult tackle = _match.Move(new MoveCommand(Team.Home, 0, At("d2"))).Tackle.Value;

            Assert.That(tackle.TakerStat, Is.EqualTo(7));
            Assert.That(tackle.DefenderStat, Is.EqualTo(5));
        }

        // RULES.md 6.3: saves.

        [Test]
        public void SaveExample_TheKeeperSavesAtD7AndHoldsTheBallOnD8()
        {
            Carrier(Team.Home, 4, "d5");
            Piece keeper = _state.GetPiece(Team.Away, 0);
            Seed(7, 5, true);

            KickResult result = _match.Kick(Kick(0, 3));

            ContestResult save = result.Contests.Single();
            Assert.That(save.Cell, Is.EqualTo(At("d7")));
            Assert.That(save.TakerWon, Is.True);
            Assert.That(string.Join(" ", result.Path), Is.EqualTo("d6 d7 d8"));
            Assert.That(result.Holder, Is.SameAs(keeper));
            Assert.That(result.GoalFor, Is.Null);
            Assert.That(_state.BallCarrier, Is.SameAs(keeper));
            Assert.That(keeper.Cell, Is.EqualTo(At("d8")));
        }

        [Test]
        public void SaveExample_OneAttemptOnlyThenTheBallIsAGoal()
        {
            Carrier(Team.Home, 4, "d5");
            Seed(7, 5, false);

            KickResult result = _match.Kick(Kick(0, 3));

            Assert.That(result.Contests.Count, Is.EqualTo(1));
            Assert.That(result.Contests[0].TakerWon, Is.False);
            Assert.That(result.ReachedGoalCell, Is.True);
            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
            Assert.That(result.To, Is.EqualTo(At("d8")));
        }

        [Test]
        public void ASaveFromAnAdjacentCellEndsOnTheKeepersCell()
        {
            Carrier(Team.Home, 4, "d5");
            Piece keeper = Put(Team.Away, 0, "c8");
            Seed(7, 5, true);

            KickResult result = _match.Kick(Kick(0, 3));

            Assert.That(result.Contests.Single().Cell, Is.EqualTo(At("d7")));
            Assert.That(string.Join(" ", result.Path), Is.EqualTo("d6 d7 c8"));
            Assert.That(_state.BallCarrier, Is.SameAs(keeper));
        }

        [Test]
        public void ASaveEndsTheKickBeforeLaterCells()
        {
            Carrier(Team.Home, 4, "d5");
            Seed(7, 5, true);

            KickResult result = _match.Kick(new KickCommand(0, 255));

            Assert.That(result.To, Is.EqualTo(At("d8")));
            Assert.That(result.Path.Count, Is.EqualTo(3));
        }

        [Test]
        public void SaveExample_ABallTwoColumnsFromTheKeeperIsAGoal()
        {
            Carrier(Team.Home, 4, "e6");
            Put(Team.Away, 0, "c8");

            KickResult result = _match.Kick(Kick(0, 2));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(result.To, Is.EqualTo(At("e8")));
            Assert.That(result.ReachedGoalCell, Is.True);
            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
            Assert.That(_state.HomeScore, Is.EqualTo(1));
            Assert.That(_state.TeamToPlay, Is.EqualTo(Team.Away));
        }

        [Test]
        public void AKeeperOutsideTheZoneHasNoSave()
        {
            Carrier(Team.Home, 4, "b5");
            Put(Team.Away, 0, "a8");

            KickResult result = _match.Kick(Kick(0, 3));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(result.To, Is.EqualTo(At("b8")));
            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
        }

        [Test]
        public void AKeeperOutsideTheZoneIsInterceptedLikeAnyPiece()
        {
            Carrier(Team.Home, 4, "a5");
            Put(Team.Away, 0, "a7");
            Seed(5, 5, true);

            KickResult result = _match.Kick(Kick(0, 3));

            ContestResult interception = result.Contests.Single();
            Assert.That(interception.Kind, Is.EqualTo(ContestKind.Interception));
            Assert.That(interception.TakerStat, Is.EqualTo(5));
            Assert.That(result.Holder, Is.SameAs(_state.GetPiece(Team.Away, 0)));
            Assert.That(result.To, Is.EqualTo(At("a7")));
        }

        [Test]
        public void LandingOnTheKeeperOutsideAGoalCellHandsItTheBallWithNoContest()
        {
            Carrier(Team.Home, 4, "d5");
            Piece keeper = Put(Team.Away, 0, "d7");
            uint before = _state.RandomState;

            KickResult result = _match.Kick(Kick(0, 2));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(_state.BallCarrier, Is.SameAs(keeper));
            Assert.That(_state.RandomState, Is.EqualTo(before));
        }

        [Test]
        public void AKeeperInTheZoneIsPassedThroughAfterAFailedSave()
        {
            Carrier(Team.Home, 4, "d4");
            Put(Team.Away, 0, "d7");
            Seed(7, 5, false);

            KickResult result = _match.Kick(Kick(0, 4));

            Assert.That(result.Contests.Count, Is.EqualTo(1));
            Assert.That(result.Contests[0].Kind, Is.EqualTo(ContestKind.Save));
            Assert.That(result.To, Is.EqualTo(At("d8")));
            Assert.That(result.GoalFor, Is.EqualTo(Team.Home));
        }

        [Test]
        public void TheKickersOwnKeeperGetsNoSave()
        {
            Carrier(Team.Home, 4, "c3");
            Put(Team.Home, 0, "d1");

            KickResult result = _match.Kick(Kick(128, 2));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(result.To, Is.EqualTo(At("c1")));
            Assert.That(result.ReachedGoalCell, Is.True);
            Assert.That(result.GoalFor, Is.EqualTo(Team.Away));
            Assert.That(_state.AwayScore, Is.EqualTo(1));
        }

        [Test]
        public void TheKickersOwnKeeperOnTheGoalCellTakesTheBackPass()
        {
            Carrier(Team.Home, 4, "c3");

            KickResult result = _match.Kick(Kick(128, 2));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(result.ReachedGoalCell, Is.True);
            Assert.That(result.GoalFor, Is.Null);
            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 0)));
        }

        // RULES.md 6.3: interceptions.

        [Test]
        public void InterceptionExample_TheInterceptorWinsAndTheKickEnds()
        {
            Carrier(Team.Home, 4, "c4");
            Piece interceptor = Put(Team.Away, 1, "c6");
            Seed(5, 5, true);

            KickResult result = _match.Kick(Kick(0, 3));

            ContestResult contest = result.Contests.Single();
            Assert.That(contest.Kind, Is.EqualTo(ContestKind.Interception));
            Assert.That(contest.Cell, Is.EqualTo(At("c6")));
            Assert.That(string.Join(" ", result.Path), Is.EqualTo("c5 c6"));
            Assert.That(result.Holder, Is.SameAs(interceptor));
            Assert.That(_state.BallCarrier, Is.SameAs(interceptor));
        }

        [Test]
        public void InterceptionExample_IfItLosesTheBallGoesOnToC7()
        {
            Carrier(Team.Home, 4, "c4");
            Put(Team.Away, 0, "a8");
            Put(Team.Away, 1, "c6");
            Seed(5, 5, false);

            KickResult result = _match.Kick(Kick(0, 3));

            Assert.That(result.Contests.Single().TakerWon, Is.False);
            Assert.That(string.Join(" ", result.Path), Is.EqualTo("c5 c6 c7"));
            Assert.That(result.IsLoose, Is.True);
            Assert.That(_state.BallCell, Is.EqualTo(At("c7")));
        }

        [Test]
        public void InterceptionExample_LandingOnThePieceNeedsNoContest()
        {
            Carrier(Team.Home, 4, "c4");
            Piece taker = Put(Team.Away, 1, "c6");
            uint before = _state.RandomState;

            KickResult result = _match.Kick(Kick(0, 2));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(_state.BallCarrier, Is.SameAs(taker));
            Assert.That(_state.RandomState, Is.EqualTo(before));
        }

        [Test]
        public void TeammatesArePassedThrough()
        {
            Carrier(Team.Home, 4, "c4");
            Put(Team.Away, 0, "a8");
            Put(Team.Home, 1, "c5");
            Put(Team.Home, 2, "c6");
            uint before = _state.RandomState;

            KickResult result = _match.Kick(Kick(0, 3));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(_state.BallCell, Is.EqualTo(At("c7")));
            Assert.That(_state.RandomState, Is.EqualTo(before));
        }

        [Test]
        public void SeveralInterceptorsEachGetAChanceInOrder()
        {
            Carrier(Team.Home, 4, "c3");
            Put(Team.Away, 1, "c4");
            Piece second = Put(Team.Away, 2, "c5");
            // Both lose at 5 v 5 for the first roll; find a seed where the first loses and the second wins.
            uint seed = 1;
            while (!(Seeds.FirstRoll(seed, 5, 5) >= 5 && Contests.Next(Contests.Next(seed)) % 10 < 5))
                seed++;
            _state.RandomState = seed;

            KickResult result = _match.Kick(Kick(0, 4));

            Assert.That(result.Contests.Count, Is.EqualTo(2));
            Assert.That(result.Contests[0].Cell, Is.EqualTo(At("c4")));
            Assert.That(result.Contests[1].Cell, Is.EqualTo(At("c5")));
            Assert.That(_state.BallCarrier, Is.SameAs(second));
        }

        [Test]
        public void AKickingKeeperInItsZoneDefendsWithSaveReach()
        {
            Carrier(Team.Home, 0, "c2");
            Put(Team.Away, 1, "c4");

            KickResult result = _match.Kick(new KickCommand(0, 100));

            ContestResult contest = result.Contests.Single();
            Assert.That(contest.Kind, Is.EqualTo(ContestKind.Interception));
            Assert.That(contest.TakerStat, Is.EqualTo(5));
            Assert.That(contest.DefenderStat, Is.EqualTo(7));
        }

        [Test]
        public void AKickingKeeperOutsideItsZoneDefendsWithStrength()
        {
            Carrier(Team.Home, 0, "a2");
            Put(Team.Away, 1, "a4");

            KickResult result = _match.Kick(new KickCommand(0, 100));

            Assert.That(result.Contests.Single().DefenderStat, Is.EqualTo(5));
        }

        [Test]
        public void AKickWithNothingInTheWayRollsNothing()
        {
            Carrier(Team.Home, 4, "c4");
            uint before = _state.RandomState;

            KickResult result = _match.Kick(Kick(64, 2));

            Assert.That(result.Contests, Is.Empty);
            Assert.That(result.Holder, Is.Null);
            Assert.That(result.ReachedGoalCell, Is.False);
            Assert.That(_state.RandomState, Is.EqualTo(before));
        }

        // RULES.md 7.2 and the state.

        [Test]
        public void TheBallStateAfterContestsIsInTheHash()
        {
            Carrier(Team.Home, 4, "c4");
            Put(Team.Away, 0, "a8");
            Put(Team.Away, 1, "c6");
            MatchState a = _state.Clone();
            MatchState b = _state.Clone();
            a.RandomState = Seeds.For(5, 5, true);
            b.RandomState = Seeds.For(5, 5, false);

            new KickCommand(0, 153).Apply(a);
            new KickCommand(0, 153).Apply(b);

            Assert.That(a.BallCarrier, Is.Not.Null);
            Assert.That(b.BallCarrier, Is.Null);
            Assert.That(a.ComputeHash(), Is.Not.EqualTo(b.ComputeHash()));
            Assert.That(MatchState.FromBytes(a.ToBytes()).ComputeHash(), Is.EqualTo(a.ComputeHash()));
        }

        // Determinism.

        [TestCase(1u)]
        [TestCase(7u)]
        [TestCase(0xCAFEF00Du)]
        public void ReplayingTurnsWithContestsGivesTheSameHash(uint seed)
        {
            var match = new Match(seed);

            // Turn 1: Home kicks long enough to cross Away's pieces; turn 2: Away kicks back
            // through Home's. Then both sides chase the ball.
            match.Kick(new KickCommand(0, 153));
            match.FinishTurn();
            for (int turn = 2; turn <= 8; turn++)
            {
                Team team = match.State.TeamToPlay;
                Piece carrier = match.State.BallCarrier;
                if (carrier != null && carrier.Team == team)
                {
                    byte direction = team == Team.Home ? (byte)0 : (byte)128;
                    var kick = new KickCommand(direction, 204);
                    if (kick.CanApply(match.State))
                        match.Kick(kick);
                }

                foreach (Piece piece in match.State.Pieces.Where(p => p.Team == team && !p.IsGoalkeeper))
                {
                    var targets = Movement.LegalDestinations(match.State, piece)
                        .Where(c => match.State.BallCell.IsAdjacentTo(c) || match.State.BallCell == c)
                        .ToList();
                    if (targets.Count > 0)
                    {
                        match.Move(new MoveCommand(team, piece.Slot, targets[0]));
                        break;
                    }
                }

                match.FinishTurn();
            }

            Match replay = Match.Replay(seed, match.Log);

            Assert.That(match.State.RandomState, Is.Not.EqualTo(seed == 0 ? 1u : seed), "a contest was rolled");
            Assert.That(replay.State.RandomState, Is.EqualTo(match.State.RandomState));
            Assert.That(replay.State.ComputeHash(), Is.EqualTo(match.State.ComputeHash()));
            // Another seed rolls other contests: the turns either stop being legal or end elsewhere.
            bool differs;
            try
            {
                differs = Match.Replay(seed + 1, match.Log).State.ComputeHash() != match.State.ComputeHash();
            }
            catch (System.InvalidOperationException)
            {
                differs = true;
            }

            Assert.That(differs, Is.True);
        }
    }
}
