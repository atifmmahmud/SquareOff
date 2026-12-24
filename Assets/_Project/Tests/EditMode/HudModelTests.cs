using KickOff.Core;
using KickOff.UI;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>What the HUD says (RULES.md 3.1, 7.3, 9) and when Finish Turn works.</summary>
    public class HudModelTests
    {
        private HudModel _model;
        private int _finished;

        [SetUp]
        public void SetUp()
        {
            _model = new HudModel();
            _finished = 0;
            _model.FinishConfirmed += () => _finished++;
        }

        private static MatchState AtTurn(int turn, int home = 0, int away = 0, bool over = false)
        {
            MatchState state = MatchState.NewMatch(1);
            state.TurnNumber = turn;
            state.HomeScore = home;
            state.AwayScore = away;
            state.IsMatchOver = over;
            state.IsKickoffTurn = false;
            return state;
        }

        private void Refresh(
            MatchState state, Team? goal = null, Turnover? turnover = null, bool canFinish = true, bool awaiting = false) =>
            _model.Refresh(state, goal, turnover, canFinish, awaiting);

        [TestCase(1, "Half 1, turn 1 of 10", "Home to play")]
        [TestCase(2, "Half 1, turn 1 of 10", "Away to play")]
        [TestCase(19, "Half 1, turn 10 of 10", "Home to play")]
        [TestCase(20, "Half 1, turn 10 of 10", "Away to play")]
        [TestCase(21, "Half 2, turn 1 of 10", "Away to play")]
        [TestCase(22, "Half 2, turn 1 of 10", "Home to play")]
        [TestCase(39, "Half 2, turn 10 of 10", "Away to play")]
        [TestCase(40, "Half 2, turn 10 of 10", "Home to play")]
        public void TurnCounterAndWhoseTurnFollowTheRules(int turn, string expectedTurn, string expectedWhose)
        {
            Refresh(AtTurn(turn));

            Assert.That(_model.TurnText, Is.EqualTo(expectedTurn));
            Assert.That(_model.WhoseTurnText, Is.EqualTo(expectedWhose));
        }

        [Test]
        public void AwayPlaysTurns20And21InARowAtHalfTime()
        {
            Refresh(AtTurn(20));
            Team first = _model.TeamToPlay;
            Refresh(AtTurn(21));

            Assert.That(first, Is.EqualTo(Team.Away));
            Assert.That(_model.TeamToPlay, Is.EqualTo(Team.Away));
        }

        [Test]
        public void AKickoffTurnSaysSo()
        {
            MatchState state = MatchState.NewMatch(1);
            Refresh(state);

            Assert.That(_model.WhoseTurnText, Is.EqualTo("Home to kick off"));
        }

        [Test]
        public void TheScoreIsShown()
        {
            Refresh(AtTurn(5, home: 2, away: 1));

            Assert.That(_model.HomeScore, Is.EqualTo(2));
            Assert.That(_model.AwayScore, Is.EqualTo(1));
        }

        [TestCase(3, 1, "Full time: Home win, 3\u20131")]
        [TestCase(0, 2, "Full time: Away win, 0\u20132")]
        [TestCase(2, 2, "Full time: Draw, 2\u20132")]
        public void TheResultIsShownAtFullTime(int home, int away, string expected)
        {
            Refresh(AtTurn(40, home, away, over: true));

            Assert.That(_model.ResultText, Is.EqualTo(expected));
            Assert.That(_model.TurnText, Is.EqualTo("Full time"));
            Assert.That(_model.WhoseTurnText, Is.Empty);
            Assert.That(_model.IsMatchOver, Is.True);
        }

        [Test]
        public void NoResultWhileTheMatchIsOn()
        {
            Refresh(AtTurn(40, 1, 0));

            Assert.That(_model.ResultText, Is.Empty);
        }

        [Test]
        public void FinishIsDisabledAtFullTimeEvenIfTheControllerAllows()
        {
            Refresh(AtTurn(40, over: true), canFinish: true);

            Assert.That(_model.FinishEnabled, Is.False);
        }

        [Test]
        public void FinishIsDisabledWhileTheControllerRefusesIt()
        {
            Refresh(AtTurn(2), Team.Home, canFinish: false);

            Assert.That(_model.FinishEnabled, Is.False);
            _model.PressFinish();
            Assert.That(_model.IsConfirming, Is.False);
            Assert.That(_finished, Is.Zero);
        }

        [Test]
        public void AGoalMessageNamesTheScorerAndTheKickoff()
        {
            Refresh(AtTurn(2, home: 1), Team.Home, canFinish: false);

            Assert.That(_model.MessageText, Does.StartWith("Goal for Home! Away kicks off."));
        }

        [Test]
        public void AGoalMessageNoLongerAsksToTapThePitch()
        {
            Refresh(AtTurn(2, home: 1), Team.Home, canFinish: false, awaiting: true);

            Assert.That(_model.MessageText, Does.Not.Contain("Tap the pitch"));
        }

        [Test]
        public void StartTurnShowsInPlaceOfFinishAfterAGoal()
        {
            Refresh(AtTurn(2, home: 1), Team.Home, canFinish: false, awaiting: true);

            Assert.That(_model.StartVisible, Is.True);
            Assert.That(_model.StartPrompt, Is.EqualTo("Away: start the kickoff turn"));
            Assert.That(HudModel.StartLabel, Is.EqualTo("Start turn"));
            Assert.That(_model.FinishEnabled, Is.False);
        }

        [Test]
        public void StartTurnIsHiddenOtherwise()
        {
            Refresh(AtTurn(3));
            Assert.That(_model.StartVisible, Is.False);
            Assert.That(_model.StartPrompt, Is.Empty);

            Refresh(AtTurn(40, home: 1, over: true), Team.Home, canFinish: false, awaiting: true);
            Assert.That(_model.StartVisible, Is.False);
        }

        [Test]
        public void PressStartRaisesOnlyWhileShowing()
        {
            int started = 0;
            _model.StartRequested += () => started++;

            Refresh(AtTurn(3));
            _model.PressStart();
            Assert.That(started, Is.Zero);

            Refresh(AtTurn(2, home: 1), Team.Home, canFinish: false, awaiting: true);
            _model.PressStart();
            Assert.That(started, Is.EqualTo(1));
        }

        [Test]
        public void FinishCannotBePressedWhileStartShowsEvenIfControllerAllows()
        {
            Refresh(AtTurn(2), canFinish: true, awaiting: true);

            Assert.That(_model.FinishEnabled, Is.False);
            _model.PressFinish();
            Assert.That(_model.IsConfirming, Is.False);
        }

        [Test]
        public void AGoalOnTheLastTurnHasNoKickoff()
        {
            Refresh(AtTurn(40, home: 1, over: true), Team.Home, canFinish: false);

            Assert.That(_model.MessageText, Is.EqualTo("Goal for Home!"));
        }

        [Test]
        public void ASurroundedTurnoverIsExplained()
        {
            var turnover = new Turnover(Team.Home, 4, Cell.Parse("c5"), 2, Cell.Parse("d4"));
            Refresh(AtTurn(2), turnover: turnover);

            Assert.That(_model.MessageText, Does.Contain("Home's carrier was surrounded"));
            Assert.That(_model.MessageText, Does.Contain("Away took the ball at d4"));
        }

        [Test]
        public void NoMessageByDefault()
        {
            Refresh(AtTurn(3));

            Assert.That(_model.MessageText, Is.Empty);
        }

        // Confirm flow.

        [Test]
        public void FinishAsksFirstAndConfirmFinishes()
        {
            Refresh(AtTurn(3));

            _model.PressFinish();
            Assert.That(_model.IsConfirming, Is.True);
            Assert.That(_model.ConfirmPrompt, Does.StartWith("Finish Home's turn?"));
            Assert.That(_finished, Is.Zero);

            _model.Confirm();
            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_model.IsConfirming, Is.False);
        }

        [Test]
        public void CancelReturnsToPlayWithoutFinishing()
        {
            Refresh(AtTurn(3));
            _model.PressFinish();

            _model.Cancel();

            Assert.That(_model.IsConfirming, Is.False);
            Assert.That(_model.FinishEnabled, Is.True);
            Assert.That(_finished, Is.Zero);
        }

        [Test]
        public void ConfirmWithoutAQuestionDoesNothing()
        {
            Refresh(AtTurn(3));

            _model.Confirm();

            Assert.That(_finished, Is.Zero);
        }

        [Test]
        public void WithConfirmationOffFinishGoesStraightThrough()
        {
            _model.ConfirmBeforeFinish = false;
            Refresh(AtTurn(3));

            _model.PressFinish();

            Assert.That(_finished, Is.EqualTo(1));
            Assert.That(_model.IsConfirming, Is.False);
        }

        [Test]
        public void ConfirmationIsOnByDefault() => Assert.That(new HudModel().ConfirmBeforeFinish, Is.True);

        [Test]
        public void AnOpenQuestionIsDroppedWhenTheTurnChanges()
        {
            Refresh(AtTurn(3));
            _model.PressFinish();

            Refresh(AtTurn(4));

            Assert.That(_model.IsConfirming, Is.False);
        }

        [Test]
        public void AnOpenQuestionIsDroppedWhenFinishBecomesImpossible()
        {
            Refresh(AtTurn(3));
            _model.PressFinish();

            Refresh(AtTurn(3), canFinish: false);
            Refresh(AtTurn(3));

            Assert.That(_model.IsConfirming, Is.False);
            _model.Confirm();
            Assert.That(_finished, Is.Zero);
        }

        [Test]
        public void ChangedIsRaisedWhenTheQuestionOpensAndCloses()
        {
            int changes = 0;
            Refresh(AtTurn(3));
            _model.Changed += () => changes++;

            _model.PressFinish();
            _model.Cancel();

            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void BackToMenuShowsOnlyAtFullTimeAndRaisesTheEvent()
        {
            int requests = 0;
            _model.BackToMenuRequested += () => requests++;

            Refresh(AtTurn(3));
            Assert.That(_model.BackToMenuVisible, Is.False);
            _model.PressBackToMenu();
            Assert.That(requests, Is.Zero);

            Refresh(AtTurn(40, 1, 0, over: true));
            Assert.That(_model.BackToMenuVisible, Is.True);
            _model.PressBackToMenu();
            Assert.That(requests, Is.EqualTo(1));
        }
    }
}
