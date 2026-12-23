using System.Linq;
using KickOff.App;
using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KickOff.Tests.EditMode
{
    /// <summary>KO-027 through the controller: refused presses, the cue, hover and the marks on the board.</summary>
    public class ControllerFeedbackTests
    {
        private BoardView _view;
        private Match _match;
        private MatchState _state;
        private MatchController _controller;
        private int _changed;

        [SetUp]
        public void SetUp()
        {
            _view = new GameObject("Board").AddComponent<BoardView>();
            _view.ReducedMotion = true;
            _match = new Match(1);
            _state = _match.State;
            _controller = new MatchController(_match, _view);
            _controller.Changed += () => _changed++;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private void Press(string cell) => _controller.Press(Cell.Parse(cell));

        private Transform Cue => _view.transform.Find("Cue");

        private Transform Hover => _view.transform.Find("Hover");

        private Transform HoverMark => _view.transform.Find("Hover mark");

        private SpriteRenderer PieceView(Team team, int slot) => _view.GetComponentsInChildren<SpriteRenderer>()
            .Single(r => r.name == $"{team} {slot}");

        private int Active(string objectName) => _view.GetComponentsInChildren<Transform>()
            .Count(t => t.name == objectName);

        [Test]
        public void AnIllegalPressGivesAShortCueAndAReasonAndChangesNothing()
        {
            uint before = _state.ComputeHash();
            Press("c4");

            Press("a6");

            Assert.That(_controller.Notice, Is.EqualTo("Too far for that piece"));
            Assert.That(Cue.gameObject.activeSelf, Is.True);
            Assert.That((Vector2)Cue.localPosition, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("a6"))));
            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
        }

        [Test]
        public void TheCuePointsAtEachKindOfRefusedPress()
        {
            Press("e6");
            Assert.That(_controller.Notice, Is.EqualTo("Not your piece"));

            Press("c4");
            Press("e6");
            Assert.That(_controller.Notice, Is.EqualTo("That cell is taken"));

            Press("b3");
            Press("b1");
            Assert.That(_controller.Notice, Is.EqualTo("Only keepers use goal cells"));

            Press("d3");
            Press("d4");
            Press("b3");
            Press("d4");
            Assert.That(_controller.Notice, Is.EqualTo("That piece is done moving"));
        }

        [Test]
        public void AFreshPressThatWorksClearsTheOldCue()
        {
            Press("c4");
            Press("a6");
            Assert.That(_controller.Notice, Is.Not.Null);

            Press("c4");

            Assert.That(_controller.Notice, Is.Null);
            Assert.That(Cue.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ANewCueReplacesTheOldOne()
        {
            Press("c4");
            Press("a6");
            Press("e6");

            Assert.That(_controller.Notice, Is.EqualTo("That cell is taken").Or.EqualTo("Not your piece"));
            Assert.That(Active("Cue"), Is.EqualTo(1));
            Assert.That((Vector2)Cue.localPosition, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("e6"))));
        }

        [Test]
        public void TheCueEndsByItselfAndTheReasonTellsTheHud()
        {
            Press("e6");
            int changed = _changed;

            _controller.TickCue(PressCue.CellSeconds + 0.01f);
            Assert.That(Cue.gameObject.activeSelf, Is.False);
            Assert.That(_controller.Notice, Is.Not.Null);
            Assert.That(_changed, Is.EqualTo(changed), "nothing to redraw yet");

            _controller.TickCue(PressCue.TextSeconds);
            Assert.That(_controller.Notice, Is.Null);
            Assert.That(_changed, Is.EqualTo(changed + 1), "the HUD is told to drop the reason");
        }

        [Test]
        public void ACueDoesNotGateInput()
        {
            Press("c4");
            Press("a6");

            // Straight away: pick the piece up and place it.
            Press("c4");
            Press("c6");

            Assert.That(_state.GetPiece(Team.Home, 4).Cell, Is.EqualTo(Cell.Parse("c6")));
        }

        [Test]
        public void TheCueIsGoneAfterFinishTurn()
        {
            Press("c4");
            Press("a6");

            _controller.FinishTurn();

            Assert.That(_controller.Notice, Is.Null);
            Assert.That(Cue.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void TheCueShakesThePieceAndReducedMotionStopsIt()
        {
            _view.ReducedMotion = false;
            Press("e6");
            _controller.TickCue(0.05f);
            Vector2 rest = BoardLayout.CellToWorld(Cell.Parse("e6"));
            Assert.That(PieceView(Team.Away, 1).transform.localPosition.x, Is.Not.EqualTo(rest.x).Within(1e-4f));
            Assert.That(PieceView(Team.Away, 1).transform.localPosition.y, Is.EqualTo(rest.y).Within(1e-4f));

            _controller.TickCue(1f);
            Assert.That((Vector2)PieceView(Team.Away, 1).transform.localPosition, Is.EqualTo(rest), "back to rest");

            _view.ReducedMotion = true;
            Press("e6");
            _controller.TickCue(0.05f);
            Assert.That((Vector2)PieceView(Team.Away, 1).transform.localPosition, Is.EqualTo(rest), "no shake");
            Assert.That(Cue.gameObject.activeSelf, Is.True, "the flash stays");
        }

        [Test]
        public void SettlingEndsTheCueOnTheView()
        {
            _view.ReducedMotion = false;
            Press("e6");
            _controller.TickCue(0.05f);

            _view.Settle();

            Assert.That(Cue.gameObject.activeSelf, Is.False);
            Assert.That((Vector2)PieceView(Team.Away, 1).transform.localPosition,
                Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("e6"))));
        }

        [Test]
        public void AnIllegalKickTellsWhyAndKeepsTheKick()
        {
            // RULES.md 8.3: c4 moves to c6 and aims north: distance 2 reaches c8 on the kickoff turn.
            Press("c4");
            Press("c6");
            Press("c6");
            Press("c6");
            Assert.That(_controller.AimDirection, Is.Not.Null);

            // A press anywhere locks north and starts charging; letting go is a tap.
            Press("a1");
            _controller.Release();

            Assert.That(_match.TurnKick, Is.Null);
            Assert.That(_controller.Notice, Is.EqualTo("No goal on a kickoff turn"));
            Assert.That(Cue.gameObject.activeSelf, Is.True);
            Assert.That((Vector2)Cue.localPosition, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("c6"))));
        }

        [Test]
        public void AKickThatLeavesThePitchSaysSo()
        {
            _state.PlacePiece(_state.GetPiece(Team.Home, 4), Cell.Parse("f4"));
            _view.Show(_state);
            Press("f4");
            Press("f4");
            _controller.Tick(0.5f);
            Press("a1");

            _controller.Release();

            Assert.That(_controller.Notice, Is.EqualTo("That kick leaves the pitch"));
        }

        // ----- Hover -----

        [Test]
        public void HoverMarksTheCellAndWhatAPressWouldDo()
        {
            _controller.Hover(Cell.Parse("a5"));
            Assert.That(Hover.gameObject.activeSelf, Is.True);
            Assert.That(HoverMark.gameObject.activeSelf, Is.False);

            _controller.Hover(Cell.Parse("b3"));
            Assert.That((Vector2)Hover.localPosition, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("b3"))));
            Assert.That(HoverMark.GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("spr_highlight_selected"));

            Press("c4");
            _controller.Hover(Cell.Parse("c6"));
            Assert.That(HoverMark.GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("spr_highlight_valid"));

            _controller.Hover(null);
            Assert.That(Hover.gameObject.activeSelf, Is.False);
            Assert.That(HoverMark.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void HoverChangesNothingAndFollowsASelectionMadeUnderIt()
        {
            uint before = _state.ComputeHash();
            _controller.Hover(Cell.Parse("c6"));
            Assert.That(HoverMark.gameObject.activeSelf, Is.False);

            Press("c4");

            Assert.That(HoverMark.gameObject.activeSelf, Is.True, "c6 is now a destination");
            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
        }

        [Test]
        public void NoHoverWhileAiming()
        {
            Press("c4");
            Press("c4");
            _controller.Hover(Cell.Parse("b3"));

            Assert.That(Hover.gameObject.activeSelf, Is.False);
        }

        // ----- Done and ball-carrier badges on the board -----

        private int ActiveBadges(string badge) => _view.GetComponentsInChildren<Transform>()
            .Count(t => t.name == badge);

        [Test]
        public void AMovedPieceIsDimmedAndGetsACheckBadgeUntilTheTurnChanges()
        {
            Assert.That(ActiveBadges("Done"), Is.Zero);

            Press("b3");
            Press("b4");

            SpriteRenderer moved = PieceView(Team.Home, 1);
            Assert.That(moved.color, Is.Not.EqualTo(Color.white));
            Assert.That(ActiveBadges("Done"), Is.EqualTo(1));
            Assert.That(PieceView(Team.Home, 2).color, Is.EqualTo(Color.white));

            _controller.FinishTurn();

            Assert.That(ActiveBadges("Done"), Is.Zero);
            Assert.That(PieceView(Team.Home, 1).color, Is.EqualTo(Color.white));
        }

        [Test]
        public void TheCarrierBadgeRidesWithTheCarrierAndSitsApartFromTheKeeperRing()
        {
            Transform badge = _view.transform.Find("Ball carrier");
            Assert.That(badge.gameObject.activeSelf, Is.True);
            Vector2 c4 = BoardLayout.CellToWorld(Cell.Parse("c4"));
            Assert.That((Vector2)badge.localPosition, Is.EqualTo(c4 + new Vector2(-0.3f, 0.3f)));

            Press("c4");
            Press("c6");

            Vector2 c6 = BoardLayout.CellToWorld(Cell.Parse("c6"));
            Assert.That((Vector2)badge.localPosition, Is.EqualTo(c6 + new Vector2(-0.3f, 0.3f)));
            Assert.That(PieceView(Team.Home, 4).sprite.name, Is.EqualTo("spr_piece_home"), "the token is unchanged");
            Assert.That(PieceView(Team.Home, 0).sprite.name, Is.EqualTo("spr_piece_home_keeper"));
        }
    }
}
