using KickOff.Core;
using KickOff.UI;
using KickOff.View;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>The pass reminder line and the blinking ball: when they show, and that they change nothing.</summary>
    public class PassReminderTests
    {
        // A state where the team to play holds the ball.
        private static MatchState CarrierToPlay()
        {
            MatchState state = MatchState.NewMatch(1);
            Assert.That(state.BallCarrier, Is.Not.Null);
            state.TurnNumber = state.BallCarrier.Team == Team.Home ? 1 : 2;
            Assert.That(state.TeamToPlay, Is.EqualTo(state.BallCarrier.Team));
            return state;
        }

        [Test]
        public void Available_WhenTeamToPlayHoldsBallAndHasNotKicked()
        {
            Assert.That(KickAvailability.IsAvailable(CarrierToPlay(), false, false), Is.True);
        }

        [Test]
        public void NotAvailable_WhileAimingWaitingOrOver()
        {
            MatchState state = CarrierToPlay();
            Assert.That(KickAvailability.IsAvailable(state, false, true), Is.False);
            Assert.That(KickAvailability.IsAvailable(state, true, false), Is.False);
            state.IsMatchOver = true;
            Assert.That(KickAvailability.IsAvailable(state, false, false), Is.False);
        }

        [Test]
        public void NotAvailable_OnOpponentsTurn()
        {
            MatchState state = CarrierToPlay();
            state.TurnNumber++;
            Assert.That(KickAvailability.IsAvailable(state, false, false), Is.False);
        }

        [Test]
        public void Reminder_ShowsOnlyWhileKickAvailable()
        {
            var model = new HudModel();
            MatchState state = CarrierToPlay();
            model.Refresh(state, null, null, true, false, null, null, true);
            Assert.That(model.ReminderVisible, Is.True);
            Assert.That(model.ReminderText, Is.EqualTo(HudModel.PassReminder));
            model.Refresh(state, null, null, true, false, null, null, false);
            Assert.That(model.ReminderVisible, Is.False);
            Assert.That(model.ReminderText, Is.Empty);
        }

        [Test]
        public void Reminder_HiddenWhenOverAwaitingStartOrConfirming()
        {
            var model = new HudModel();
            MatchState state = CarrierToPlay();
            model.Refresh(state, null, null, true, true, null, null, true);
            Assert.That(model.ReminderVisible, Is.False);

            model.Refresh(state, null, null, true, false, null, null, true);
            model.PressFinish();
            Assert.That(model.ReminderVisible, Is.False);
            model.Cancel();
            Assert.That(model.ReminderVisible, Is.True);

            state.IsMatchOver = true;
            model.Refresh(state, null, null, false, false, null, null, true);
            Assert.That(model.ReminderVisible, Is.False);
        }

        [Test]
        public void Reminder_DoesNotHideMessageOrHint()
        {
            var model = new HudModel();
            MatchState state = CarrierToPlay();
            model.Refresh(state, null, null, true, false, "Not your piece", "Select a piece", true);
            Assert.That(model.MessageText, Is.EqualTo("Not your piece"));
            Assert.That(model.ReminderVisible, Is.True);
            model.Refresh(state, null, null, true, false, null, "Select a piece", true);
            Assert.That(model.MessageText, Is.EqualTo("Select a piece"));
            Assert.That(model.ReminderVisible, Is.True);
        }

        [Test]
        public void Blink_PulsesAndStopsAtFullStrength()
        {
            var blink = new BallBlink();
            Assert.That(blink.Alpha, Is.EqualTo(1f));
            blink.SetActive(true);
            blink.Tick(BallBlink.PeriodSeconds / 2f);
            Assert.That(blink.Alpha, Is.EqualTo(BallBlink.MinAlpha).Within(0.001f));
            Assert.That(blink.Scale, Is.EqualTo(BallBlink.MaxScale).Within(0.001f));
            blink.SetActive(false);
            Assert.That(blink.Alpha, Is.EqualTo(1f));
            Assert.That(blink.Scale, Is.EqualTo(1f));
        }

        [Test]
        public void Blink_ReducedMotionStaysSteady()
        {
            var blink = new BallBlink { ReducedMotion = true };
            blink.SetActive(true);
            blink.Tick(0.6f);
            Assert.That(blink.Alpha, Is.EqualTo(1f));
            Assert.That(blink.Scale, Is.EqualTo(1f));
        }
    }
}
