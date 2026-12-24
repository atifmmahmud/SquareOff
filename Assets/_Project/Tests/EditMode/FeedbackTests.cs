using System.Collections.Generic;
using System.Linq;
using KickOff.Core;
using KickOff.Input;
using KickOff.UI;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KickOff.Tests.EditMode
{
    /// <summary>KO-027: hover, refused-press reasons and cues, done and ball-carrier marks. Presentation only.</summary>
    public class FeedbackTests
    {
        private Match _match;
        private MatchState _state;

        [SetUp]
        public void SetUp()
        {
            _match = new Match(1);
            _state = _match.State;
        }

        private static Cell At(string name) => Cell.Parse(name);

        private Piece Home(int slot) => _state.GetPiece(Team.Home, slot);

        private void MoveHome(int slot, string cell) =>
            _match.Move(new MoveCommand(Team.Home, slot, At(cell)));

        // ----- Hover -----

        private HoverInfo Resolve(Piece selected, string cell, bool blocked = false) =>
            HoverResolver.Resolve(
                _state, selected,
                selected == null ? new List<Cell>() : Movement.LegalDestinations(_state, selected),
                blocked, cell == null ? (Cell?)null : At(cell));

        [Test]
        public void HoverIsNoneOffThePitchWhileBlockedAndAtFullTime()
        {
            Assert.That(Resolve(null, null).Kind, Is.EqualTo(HoverKind.None));
            Assert.That(Resolve(null, "c4", blocked: true).Kind, Is.EqualTo(HoverKind.None));

            _state.IsMatchOver = true;
            Assert.That(Resolve(null, "c4").Kind, Is.EqualTo(HoverKind.None));
        }

        [Test]
        public void HoverOnAPieceOfTheTeamToPlayIsAPieceAndOnAnythingElseIsACell()
        {
            Assert.That(Resolve(null, "b3"), Is.EqualTo(new HoverInfo(At("b3"), HoverKind.Piece)));
            Assert.That(Resolve(null, "e6").Kind, Is.EqualTo(HoverKind.Cell), "an Away piece on Home's turn");
            Assert.That(Resolve(null, "a5").Kind, Is.EqualTo(HoverKind.Cell), "an empty cell");
        }

        [Test]
        public void HoverOnAPieceThatHasMovedIsOnlyACellUnlessItCarriesTheBall()
        {
            MoveHome(1, "b4");
            Assert.That(Resolve(null, "b4").Kind, Is.EqualTo(HoverKind.Cell));

            // A carrier that has moved can still aim, so a press would pick it up.
            MoveHome(4, "c5");
            Assert.That(Resolve(null, "c5").Kind, Is.EqualTo(HoverKind.Piece));
        }

        [Test]
        public void HoverOnADestinationOfTheSelectedPieceIsADestination()
        {
            Assert.That(Resolve(Home(4), "c6").Kind, Is.EqualTo(HoverKind.Destination));
            Assert.That(Resolve(Home(4), "c7").Kind, Is.EqualTo(HoverKind.Cell), "out of reach");
            Assert.That(Resolve(Home(4), "b3").Kind, Is.EqualTo(HoverKind.Piece), "another piece to pick up");
        }

        // ----- Why a press did nothing -----

        private PressRejection Why(string selected, string cell, bool aiming = false) =>
            PressFeedback.Evaluate(_state, selected == null ? null : _state.PieceAt(At(selected)), aiming, At(cell));

        [Test]
        public void ARefusedPressSaysWhy()
        {
            Assert.That(Why(null, "e6"), Is.EqualTo(PressRejection.NotYourPiece), "an opponent's piece");
            Assert.That(Why("c4", "e6"), Is.EqualTo(PressRejection.Occupied), "a destination held by an opponent");
            Assert.That(Why("c4", "a6"), Is.EqualTo(PressRejection.OutOfReach), "two columns for Side 1");
            Assert.That(Why("b3", "b1"), Is.EqualTo(PressRejection.GoalCell), "an outfield piece, a goal cell");

            _state.PlacePiece(Home(0), At("c2"));
            Assert.That(Why("c2", "c3"), Is.EqualTo(PressRejection.KeeperZone), "in reach but outside its end rows");
        }

        [Test]
        public void ARefusedPressOnADonePieceSaysItIsDone()
        {
            MoveHome(3, "d4");

            Assert.That(Why(null, "d4"), Is.EqualTo(PressRejection.AlreadyMoved), "picking it up");
            Assert.That(Why("b3", "d4"), Is.EqualTo(PressRejection.AlreadyMoved), "putting another on it, then a piece of ours that is done");

            MoveHome(4, "c5");
            Assert.That(Why("c5", "c6"), Is.EqualTo(PressRejection.AlreadyMoved), "a moved carrier selected to aim cannot move again");
        }

        [Test]
        public void PressesThatDoSomethingOrNothingWantedAreNotRefused()
        {
            Assert.That(Why(null, "a5"), Is.EqualTo(PressRejection.None), "grass with nothing selected");
            Assert.That(Why(null, "b3"), Is.EqualTo(PressRejection.None), "picks a piece up");
            Assert.That(Why("c4", "c6"), Is.EqualTo(PressRejection.None), "a legal move");
            Assert.That(Why("c4", "c4"), Is.EqualTo(PressRejection.None), "the selected piece again");
            Assert.That(Why("c4", "b3"), Is.EqualTo(PressRejection.None), "switching piece");
            Assert.That(Why("c4", "c7", aiming: true), Is.EqualTo(PressRejection.None), "locks the aim");
            Assert.That(PressFeedback.Evaluate(_state, null, false, null), Is.EqualTo(PressRejection.None), "off the pitch");

            _state.IsMatchOver = true;
            Assert.That(Why(null, "e6"), Is.EqualTo(PressRejection.None));
        }

        [Test]
        public void AnIllegalKickSaysWhy()
        {
            // RULES.md 6.2: the carrier on f4 aiming at column f has no first cell.
            _state.PlacePiece(Home(4), At("f4"));
            Assert.That(PressFeedback.EvaluateKick(_state, new KickCommand(64, 0)), Is.EqualTo(PressRejection.KickOffPitch));

            // RULES.md 8.3: c6 aiming north with distance 2 reaches c8 on a kickoff turn.
            _state.PlacePiece(Home(4), At("c6"));
            Assert.That(_state.IsKickoffTurn, Is.True);
            Assert.That(PressFeedback.EvaluateKick(_state, new KickCommand(0, 0)), Is.EqualTo(PressRejection.KickoffGoal));
            Assert.That(PressFeedback.EvaluateKick(_state, new KickCommand(0, 51)), Is.EqualTo(PressRejection.None), "distance 1 is legal");
        }

        [Test]
        public void EveryReasonFitsOnOneShortLine()
        {
            foreach (PressRejection r in System.Enum.GetValues(typeof(PressRejection)))
            {
                string text = PressFeedback.Text(r);
                if (r == PressRejection.None)
                {
                    Assert.That(text, Is.Empty);
                    continue;
                }

                Assert.That(text, Is.Not.Empty, r.ToString());
                Assert.That(text.Length, Is.LessThanOrEqualTo(30), r.ToString());
                Assert.That(text.All(c => c <= '\u00ff'), Is.True, "only characters in the font atlas");
            }
        }

        // ----- The cue -----

        [Test]
        public void ACueFlashesAndShakesThenEnds()
        {
            var cue = new PressCue();
            Assert.That(cue.Active, Is.False);

            cue.Start(At("c7"), "Too far for that piece", hasPiece: true, reducedMotion: false);
            Assert.That(cue.CellVisible && cue.TextVisible, Is.True);
            Assert.That(cue.Alpha, Is.EqualTo(1f));

            cue.Tick(PressCue.CellSeconds * 0.1f);
            Assert.That(cue.Alpha, Is.EqualTo(0.9f).Within(1e-4f));
            Assert.That(cue.ShakeOffset, Is.Not.Zero);
            Assert.That(Mathf.Abs(cue.ShakeOffset), Is.LessThanOrEqualTo(PressCue.ShakeAmplitude));

            cue.Tick(PressCue.CellSeconds);
            Assert.That(cue.CellVisible, Is.False);
            Assert.That(cue.ShakeOffset, Is.Zero);
            Assert.That(cue.TextVisible, Is.True, "the reason outlasts the flash");

            Assert.That(cue.Tick(PressCue.TextSeconds), Is.True, "reports the moment the reason goes");
            Assert.That(cue.Active, Is.False);
            Assert.That(cue.Tick(1f), Is.False);
        }

        [Test]
        public void ANewCueReplacesTheOldAndDoesNotStack()
        {
            var cue = new PressCue();
            cue.Start(At("c7"), "first", true, false);
            cue.Tick(0.3f);

            cue.Start(At("a1"), "second", false, false);

            Assert.That(cue.Cell, Is.EqualTo(At("a1")));
            Assert.That(cue.Text, Is.EqualTo("second"));
            Assert.That(cue.Alpha, Is.EqualTo(1f), "time starts again");
            Assert.That(cue.ShakeOffset, Is.Zero, "no piece there to shake");
        }

        [Test]
        public void ReducedMotionKeepsTheFlashSteadyAndNeverShakes()
        {
            var cue = new PressCue();
            cue.Start(At("c7"), "x", hasPiece: true, reducedMotion: true);

            for (float t = 0f; t < PressCue.CellSeconds - 0.05f; t += 0.05f)
            {
                Assert.That(cue.ShakeOffset, Is.Zero);
                Assert.That(cue.Alpha, Is.EqualTo(1f));
                cue.Tick(0.05f);
            }

            cue.Tick(0.1f);
            Assert.That(cue.CellVisible, Is.False, "it still ends");
        }

        [Test]
        public void ClearingEndsACueAtOnceAndBadTimeChangesNothing()
        {
            var cue = new PressCue();
            cue.Start(At("c7"), "x", true, false);
            cue.Tick(float.NaN);
            cue.Tick(-1f);
            Assert.That(cue.Alpha, Is.EqualTo(1f));

            cue.Clear();
            Assert.That(cue.Active || cue.CellVisible || cue.TextVisible, Is.False);
            Assert.That(cue.Text, Is.Empty);
        }

        [Test]
        public void ACueWithNoReasonShowsNoText()
        {
            var cue = new PressCue();
            cue.Start(At("c7"), null, true, false);

            Assert.That(cue.TextVisible, Is.False);
            Assert.That(cue.CellVisible, Is.True);
        }

        // ----- Done and ball-carrier marks -----

        private PieceMark Mark(PieceMark[] marks, Team team, int slot) => marks[BoardView.IndexOf(_state.GetPiece(team, slot))];

        [Test]
        public void MovedPiecesAreDoneAndTheOthersAreNot()
        {
            Assert.That(PieceMarks.Compute(_state).Count(m => m.Done), Is.Zero);

            MoveHome(1, "b4");
            MoveHome(2, "e4");

            PieceMark[] marks = PieceMarks.Compute(_state);
            Assert.That(marks.Count(m => m.Done), Is.EqualTo(2));
            Assert.That(Mark(marks, Team.Home, 1).Done && Mark(marks, Team.Home, 2).Done, Is.True);
        }

        [Test]
        public void DoneIsClearedWhenTheTurnChanges()
        {
            MoveHome(1, "b4");
            _match.FinishTurn();

            Assert.That(PieceMarks.Compute(_state).Count(m => m.Done), Is.Zero);
        }

        [Test]
        public void TheKickerIsDoneEvenIfItNeverMoved()
        {
            _match.Kick(new KickCommand(0, 0));

            PieceMark[] marks = PieceMarks.Compute(_state);
            Assert.That(marks.Count(m => m.Done), Is.EqualTo(1));
            Assert.That(Mark(marks, Team.Home, 4).Done, Is.True);
        }

        [Test]
        public void TheBadgeIsOnTheCarrierAndFollowsItThroughAKick()
        {
            Assert.That(PieceMarks.Compute(_state).Count(m => m.CarriesBall), Is.EqualTo(1));
            Assert.That(Mark(PieceMarks.Compute(_state), Team.Home, 4).CarriesBall, Is.True);

            // Home's slot 3 stands on c6 and takes the pass.
            _state.PlacePiece(Home(3), At("c6"));
            _match.Kick(new KickCommand(0, 0));

            PieceMark[] marks = PieceMarks.Compute(_state);
            Assert.That(marks.Count(m => m.CarriesBall), Is.EqualTo(1));
            Assert.That(Mark(marks, Team.Home, 3).CarriesBall, Is.True);
            Assert.That(Mark(marks, Team.Home, 4).CarriesBall, Is.False);
        }

        [Test]
        public void TheBadgeIsGoneWhileTheBallIsLoose()
        {
            _match.Kick(new KickCommand(0, 0));

            Assert.That(_state.BallCarrier, Is.Null);
            Assert.That(PieceMarks.Compute(_state).Count(m => m.CarriesBall), Is.Zero);
        }

        [Test]
        public void TheBadgeFollowsATurnover()
        {
            // RULES.md 7.3: three opponents next to the carrier when the turn ends take the ball.
            _state.PlacePiece(_state.GetPiece(Team.Away, 1), At("b5"));
            _state.PlacePiece(_state.GetPiece(Team.Away, 2), At("c5"));
            _state.PlacePiece(_state.GetPiece(Team.Away, 3), At("d5"));

            _match.FinishTurn();

            Assert.That(_state.BallCarrier.Team, Is.EqualTo(Team.Away));
            PieceMark[] marks = PieceMarks.Compute(_state);
            Assert.That(marks.Count(m => m.CarriesBall), Is.EqualTo(1));
            Assert.That(marks[BoardView.IndexOf(_state.BallCarrier)].CarriesBall, Is.True);
        }

        [Test]
        public void MarksNeedAState()
        {
            Assert.Throws<System.ArgumentNullException>(() => PieceMarks.Compute(null));
        }

        // ----- HUD notice, layout and menu follow-ups -----

        [Test]
        public void TheHudShowsANoticeOnlyWhenThereIsNothingElseToSay()
        {
            var hud = new HudModel();

            hud.Refresh(_state, null, null, true, false, "Too far for that piece");
            Assert.That(hud.MessageText, Is.EqualTo("Too far for that piece"));

            hud.Refresh(_state, null, null, true, false, null);
            Assert.That(hud.MessageText, Is.Empty);

            hud.Refresh(_state, Team.Away, null, true, true, "Too far for that piece");
            Assert.That(hud.MessageText, Does.StartWith("Goal for Away"));

            _state.IsMatchOver = true;
            hud.Refresh(_state, null, null, false, false, "Too far for that piece");
            Assert.That(hud.MessageText, Is.Empty);
        }

        [Test]
        public void TheSidePanelWidthIsTheSameAtEveryScaleOfTheSameScreenAndStaysInItsLimits()
        {
            Assert.That(HudLayout.ScaleFactor(1920, 1080), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(HudLayout.ScaleFactor(960, 540), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(HudLayout.SideWidth(1920, 1080), Is.EqualTo(HudLayout.SideWidth(1280, 720)).Within(0.5f));
            Assert.That(HudLayout.SideWidth(1920, 1080), Is.InRange(HudLayout.MinSidePanelWidth, HudLayout.SidePanelWidth));
            Assert.That(HudLayout.SideWidth(2560, 1080), Is.EqualTo(HudLayout.SidePanelWidth), "wide screens cap");
            Assert.That(HudLayout.SideWidth(1000, 1000), Is.EqualTo(HudLayout.MinSidePanelWidth), "narrow screens floor");
            Assert.That(HudLayout.ScaleFactor(0, 0), Is.EqualTo(1f));
        }

        [Test]
        public void HowToPlayAgreesWithTheRulesOnTheTurnAndTheKick()
        {
            string body = string.Join("\n", HelpModel.Pages.Select(p => p.Body));

            Assert.That(body, Does.Contain("cannot move later in that turn"));
            Assert.That(body, Does.Not.Contain("cannot move that turn"));
            Assert.That(body, Does.Contain("tap it again"), "RULES.md 5.1: two taps to aim");
            Assert.That(body, Does.Contain("3").Or.Contain("three"), "RULES.md 7.3");
        }
    }
}
