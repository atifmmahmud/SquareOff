using System.Linq;
using KickOff.Core;
using KickOff.UI;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>What the contest popup says and when it moves on (RULES.md 7.4).</summary>
    public class ContestPopupModelTests
    {
        private ContestPopupModel _model;
        private int _changed;

        [SetUp]
        public void SetUp()
        {
            _model = new ContestPopupModel();
            _changed = 0;
            _model.Changed += () => _changed++;
        }

        private static Piece P(Team team, int slot, string cell) =>
            new Piece(team, slot, PlayerStats.DefaultOutfield, Cell.Parse(cell));

        private static ContestResult Make(
            ContestKind kind, string cell, Team takerTeam, int a, int b, bool win,
            bool takerSave = false, bool defSave = false)
        {
            Team other = takerTeam == Team.Home ? Team.Away : Team.Home;
            return new ContestResult(
                kind, Cell.Parse(cell), P(takerTeam, takerSlot(kind), cell), P(other, 1, cell),
                a, b, win ? 0 : a + b - 1, takerSave, defSave);
        }

        private static int takerSlot(ContestKind kind) => kind == ContestKind.Save ? 0 : 2;

        [TestCase(5, 5, 50, 50)]
        [TestCase(7, 5, 58, 42)]
        [TestCase(1, 10, 9, 91)]
        [TestCase(10, 1, 91, 9)]
        [TestCase(1, 2, 33, 67)]
        [TestCase(2, 1, 67, 33)]
        public void PercentSplitRoundsToNearestAndSumsTo100(int a, int b, int taker, int defender)
        {
            int percent = ContestPopupModel.TakerPercent(a, b);

            Assert.That(percent, Is.EqualTo(taker));
            Assert.That(100 - percent, Is.EqualTo(defender));
        }

        [Test]
        public void EveryStatPairSumsTo100OnScreen()
        {
            for (int a = 1; a <= 10; a++)
            {
                for (int b = 1; b <= 10; b++)
                {
                    _model.Clear();
                    _model.Enqueue(new[] { Make(ContestKind.Tackle, "c4", Team.Home, a, b, true) });
                    Assert.That(_model.Home.Percent + _model.Away.Percent, Is.EqualTo(100), $"{a} v {b}");
                }
            }
        }

        [Test]
        public void TackleOddsSentenceNamesBothSidesStatsAndPercents()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });

            Assert.That(_model.OddsText, Is.EqualTo(
                "Tackle on d5: Home Strength 5 vs Away Strength 5, Home 50% / Away 50%"));
            Assert.That(_model.Title, Is.EqualTo("Tackle on d5"));
        }

        [Test]
        public void OddsSentenceListsHomeFirstWhenAwayIsTheTaker()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Away, 7, 5, true) });

            Assert.That(_model.OddsText, Is.EqualTo(
                "Tackle on d5: Home Strength 5 vs Away Strength 7, Home 42% / Away 58%"));
            Assert.That(_model.Home.Role, Is.EqualTo("carrier"));
            Assert.That(_model.Away.Role, Is.EqualTo("tackler"));
        }

        [Test]
        public void KeeperSaveShowsSaveReachAndTheRulesExample()
        {
            _model.Enqueue(new[] { Make(ContestKind.Save, "c8", Team.Away, 7, 5, true, takerSave: true) });

            Assert.That(_model.OddsText, Is.EqualTo(
                "Save on c8: Home Strength 5 vs Away Save/Reach 7, Home 42% / Away 58%"));
            Assert.That(_model.Away.Stat, Is.EqualTo("Save/Reach 7"));
            Assert.That(_model.Away.Role, Is.EqualTo("keeper"));
            Assert.That(_model.Home.Role, Is.EqualTo("kicker"));
        }

        [Test]
        public void AKeeperCarrierInItsZoneIsShownWithSaveReach()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "c1", Team.Away, 5, 7, false, defSave: true) });

            Assert.That(_model.Home.Stat, Is.EqualTo("Save/Reach 7"));
            Assert.That(_model.Away.Stat, Is.EqualTo("Strength 5"));
        }

        [Test]
        public void ResultTextForWinsAndLosses()
        {
            Assert.That(
                ContestPopupModel.ResultSentence(Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true)),
                Is.EqualTo("Home won the tackle and took the ball."));
            Assert.That(
                ContestPopupModel.ResultSentence(Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, false)),
                Is.EqualTo("Away held on to the ball."));
            Assert.That(
                ContestPopupModel.ResultSentence(Make(ContestKind.Interception, "c6", Team.Away, 5, 5, true)),
                Is.EqualTo("Away intercepted the ball at c6."));
            Assert.That(
                ContestPopupModel.ResultSentence(Make(ContestKind.Interception, "c6", Team.Away, 5, 5, false)),
                Is.EqualTo("Away missed the interception. The ball goes on."));
            Assert.That(
                ContestPopupModel.ResultSentence(Make(ContestKind.Save, "c8", Team.Away, 7, 5, true, true)),
                Is.EqualTo("Away keeper saved it at c8 and has the ball."));
            Assert.That(
                ContestPopupModel.ResultSentence(Make(ContestKind.Save, "c8", Team.Away, 7, 5, false, true)),
                Is.EqualTo("Away keeper failed to save it. The ball goes on."));
        }

        [Test]
        public void OddsThenWinnerThenGone()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });
            Assert.That(_model.IsVisible, Is.True);
            Assert.That(_model.Step, Is.EqualTo(ContestStep.Odds));
            Assert.That(_model.ResultText, Is.Empty);
            Assert.That(_model.Home.IsWinner, Is.False);

            _model.Skip();
            Assert.That(_model.Step, Is.EqualTo(ContestStep.Result));
            Assert.That(_model.ResultText, Is.Not.Empty);
            Assert.That(_model.Home.IsWinner, Is.True);
            Assert.That(_model.Away.IsWinner, Is.False);

            _model.Skip();
            Assert.That(_model.IsVisible, Is.False);
        }

        [Test]
        public void AutoAdvancesThroughBothStepsAndHides()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, false) });

            Run(ContestPopupModel.OddsSeconds + 0.01f);
            Assert.That(_model.Step, Is.EqualTo(ContestStep.Result));

            Run(ContestPopupModel.ResultSeconds + 0.01f);
            Assert.That(_model.IsVisible, Is.False);
        }

        [Test]
        public void SeveralContestsShowInOrderWithACount()
        {
            _model.Enqueue(new[]
            {
                Make(ContestKind.Interception, "c5", Team.Away, 5, 5, false),
                Make(ContestKind.Interception, "c6", Team.Away, 5, 5, false),
                Make(ContestKind.Save, "c8", Team.Away, 7, 5, true, true)
            });

            Assert.That(_model.Title, Is.EqualTo("Interception on c5"));
            Assert.That(_model.CountText, Is.EqualTo("1 of 3"));
            Assert.That(_model.PendingCount, Is.EqualTo(2));

            _model.Skip();
            _model.Skip();
            Assert.That(_model.Title, Is.EqualTo("Interception on c6"));
            Assert.That(_model.Step, Is.EqualTo(ContestStep.Odds));
            Assert.That(_model.CountText, Is.EqualTo("2 of 3"));

            _model.Skip();
            _model.Skip();
            Assert.That(_model.Title, Is.EqualTo("Save on c8"));
            Assert.That(_model.CountText, Is.EqualTo("3 of 3"));

            _model.Skip();
            _model.Skip();
            Assert.That(_model.IsVisible, Is.False);
            Assert.That(_model.CountText, Is.Empty);
        }

        [Test]
        public void ContestsAddedWhileShowingJoinTheEndOfTheQueue()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });
            _model.Enqueue(new[] { Make(ContestKind.Save, "c8", Team.Home, 7, 5, true, true) });

            Assert.That(_model.Title, Is.EqualTo("Tackle on d5"));
            Assert.That(_model.CountText, Is.EqualTo("1 of 2"));
            _model.Skip();
            _model.Skip();
            Assert.That(_model.Title, Is.EqualTo("Save on c8"));
        }

        [Test]
        public void ANewTurnClearsTheQueue()
        {
            _model.Sync(1, false);
            _model.Enqueue(new[]
            {
                Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true),
                Make(ContestKind.Tackle, "d6", Team.Home, 5, 5, true)
            });

            _model.Sync(1, false);
            Assert.That(_model.IsVisible, Is.True);

            _model.Sync(2, false);
            Assert.That(_model.IsVisible, Is.False);
            Assert.That(_model.PendingCount, Is.Zero);
        }

        [Test]
        public void ContestsOfTheKickThatStartedANewTurnSurviveTheSyncBeforeThem()
        {
            _model.Sync(1, false);

            // A goal ends the turn at once: the controller reports turn 2 with the contests.
            _model.Sync(2, false);
            _model.Enqueue(new[] { Make(ContestKind.Save, "c8", Team.Away, 7, 5, false, true) });
            _model.Sync(2, false);

            Assert.That(_model.IsVisible, Is.True);
        }

        [Test]
        public void TheEndOfTheMatchClearsTheQueue()
        {
            _model.Sync(40, false);
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });

            _model.Sync(40, true);

            Assert.That(_model.IsVisible, Is.False);
        }

        [Test]
        public void SkipAndTickWhileHiddenDoNothing()
        {
            _model.Skip();
            _model.Tick(5f);
            _model.Clear();

            Assert.That(_model.IsVisible, Is.False);
            Assert.That(_changed, Is.Zero);
        }

        [Test]
        public void AStalledFrameDoesNotSkipSeveralSteps()
        {
            _model.Enqueue(new[]
            {
                Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true),
                Make(ContestKind.Tackle, "d6", Team.Home, 5, 5, true)
            });

            _model.Tick(60f);

            Assert.That(_model.Title, Is.EqualTo("Tackle on d5"));
            Assert.That(_model.Step, Is.EqualTo(ContestStep.Odds));
        }

        [Test]
        public void TheBarSettlesOnHomesShare()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 7, 5, true) });
            Assert.That(_model.HomeBarShare, Is.EqualTo(0.5f).Within(0.001f));

            Run(ContestPopupModel.RevealSeconds + 0.05f);

            Assert.That(_model.HomeBarShare, Is.EqualTo(0.58f).Within(0.001f));
        }

        [Test]
        public void ReducedMotionShowsTheFinalBarAtOnceWithTheSameNumbers()
        {
            _model.ReducedMotion = true;
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 7, 5, true) });

            Assert.That(_model.HomeBarShare, Is.EqualTo(0.58f).Within(0.001f));
            Assert.That(_model.Home.Percent, Is.EqualTo(58));
            Assert.That(_model.Away.Percent, Is.EqualTo(42));
        }

        [Test]
        public void SideNamesCarryAShapeAsWellAsAColour()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });

            Assert.That(_model.Home.Shape, Is.EqualTo("circle"));
            Assert.That(_model.Away.Shape, Is.EqualTo("square"));
        }

        [Test]
        public void HintSaysSkipUntilTheLastStep()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });
            Assert.That(_model.HintText, Is.EqualTo("Tap to skip"));
            _model.Skip();
            Assert.That(_model.HintText, Is.EqualTo("Tap to dismiss"));
        }

        [Test]
        public void APressOnTheLastStepOfTheCardDismissesItAndIsConsumed()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });
            _model.Skip();

            // The caller asks whether the card is under the press before the model hides it.
            bool consumed = _model.Press(overCard: true);

            Assert.That(_model.IsVisible, Is.False);
            Assert.That(consumed, Is.True);
        }

        [Test]
        public void APressOffTheCardSkipsButIsNotConsumed()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });

            Assert.That(_model.Press(overCard: false), Is.False);
            Assert.That(_model.Step, Is.EqualTo(ContestStep.Result));
        }

        [Test]
        public void TickOnlyRedrawsWhileTheBarSettlesOrAStepChanges()
        {
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });
            Run(ContestPopupModel.RevealSeconds + 0.2f);
            int before = _changed;

            _model.Tick(0.016f);
            _model.Tick(0.016f);
            Assert.That(_changed, Is.EqualTo(before));

            Run(ContestPopupModel.OddsSeconds);
            Assert.That(_changed, Is.GreaterThan(before));
        }

        [Test]
        public void ReducedMotionDoesNotRedrawOnEveryTick()
        {
            _model.ReducedMotion = true;
            _model.Enqueue(new[] { Make(ContestKind.Tackle, "d5", Team.Home, 5, 5, true) });
            int before = _changed;

            _model.Tick(0.016f);

            Assert.That(_changed, Is.EqualTo(before));
        }

        [Test]
        public void ContestsOfTheKickThatEndsTheMatchAreNotShown()
        {
            _model.Sync(40, false);

            _model.Sync(40, true);
            _model.Enqueue(new[] { Make(ContestKind.Save, "c8", Team.Away, 7, 5, true, true) });

            Assert.That(_model.IsVisible, Is.False);
        }

        private void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f)
                _model.Tick(0.1f);
        }
    }
}
