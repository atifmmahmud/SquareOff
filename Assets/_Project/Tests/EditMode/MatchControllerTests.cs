using System;
using System.Linq;
using KickOff.App;
using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KickOff.Tests.EditMode
{
    public class MatchControllerTests
    {
        private BoardView _view;
        private Match _match;
        private MatchState _state;
        private MatchController _controller;

        [SetUp]
        public void SetUp()
        {
            _view = new GameObject("Board").AddComponent<BoardView>();
            // These tests read final positions straight after an action.
            _view.ReducedMotion = true;
            _match = new Match(1);
            _state = _match.State;
            _controller = new MatchController(_match, _view);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private void Press(string cell) => _controller.Press(Cell.Parse(cell));

        private int Shown(string spriteName) => _view
            .GetComponentsInChildren<SpriteRenderer>()
            .Count(renderer => renderer.sprite.name == spriteName);

        [Test]
        public void SelectThenPlaceMovesThePieceForGood()
        {
            Press("c4");
            Assert.That(Shown("spr_highlight_selected"), Is.EqualTo(1));
            Assert.That(Shown("spr_highlight_valid"), Is.GreaterThan(0));

            Press("c6");

            Piece carrier = _state.GetPiece(Team.Home, 4);
            Assert.That(carrier.Cell, Is.EqualTo(Cell.Parse("c6")));
            Assert.That(carrier.HasMoved, Is.True);
            Assert.That(_state.BallCarrier, Is.SameAs(carrier));
            Assert.That(Shown("spr_highlight_selected") + Shown("spr_highlight_valid"), Is.Zero);

            // No undo: the placed piece cannot be picked up again.
            Press("c6");
            Press("c4");
            Assert.That(carrier.Cell, Is.EqualTo(Cell.Parse("c6")));
        }

        [Test]
        public void AnIllegalPlacementChangesNothing()
        {
            uint before = _state.ComputeHash();

            Press("c4");
            Press("c7");

            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
        }

        [Test]
        public void FinishTurnLogsTheMovesAndPassesPlay()
        {
            Press("c4");
            Press("c6");
            Press("b3");

            _controller.FinishTurn();

            Assert.That(_match.Log.Count, Is.EqualTo(1));
            Assert.That(_match.Log[0].Moves.Count, Is.EqualTo(1));
            Assert.That(_state.TeamToPlay, Is.EqualTo(Team.Away));
            Assert.That(Shown("spr_highlight_selected") + Shown("spr_highlight_valid"), Is.Zero);

            Press("e6");
            Assert.That(Shown("spr_highlight_selected"), Is.EqualTo(1));
        }

        [Test]
        public void FinishTurnDoesNothingOnceTheMatchIsOver()
        {
            for (int i = 0; i <= MatchState.TotalTurns; i++)
                _controller.FinishTurn();

            Assert.That(_match.Log.Count, Is.EqualTo(MatchState.TotalTurns));
        }

        private Transform Marker => _view.transform.Find("Aim");

        [Test]
        public void TappingTheCarrierTwiceShowsATurningMarker()
        {
            uint before = _state.ComputeHash();
            Press("c4");
            Assert.That(Marker.gameObject.activeSelf, Is.False);
            Assert.That(_controller.AimDirection, Is.Null);

            Press("c4");

            Assert.That(Marker.gameObject.activeSelf, Is.True);
            Assert.That((Vector2)Marker.localPosition, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("c4"))));
            Assert.That(Shown("spr_highlight_valid"), Is.Zero);
            Assert.That(_controller.AimDirection, Is.EqualTo(0));

            // Outfield Kick Accuracy 5: a quarter circle in half a second, toward column f.
            _controller.Tick(0.5f);
            Assert.That(_controller.AimDirection, Is.EqualTo(64));
            Assert.That(Vector3.Distance(Marker.up, Vector3.right), Is.LessThan(0.001f));
            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
        }

        private Transform Bar => _view.transform.Find("Power");

        private float BarFill => Bar.Find("Fill").localScale.x;

        // Taps the carrier twice, lifting both times, then lets the marker turn a quarter circle.
        private void StartAiming()
        {
            Press("c4");
            _controller.Release();
            Press("c4");
            _controller.Release();
            _controller.Tick(0.5f);
        }

        [Test]
        public void ReleasingTheTapThatStartsAimingDoesNotKick()
        {
            Press("c4");
            _controller.Release();
            Press("c4");
            _controller.Tick(0.5f);

            _controller.Release();

            Assert.That(_match.TurnKick, Is.Null);
            _controller.Tick(0.5f);
            Assert.That(_controller.AimDirection, Is.EqualTo(128));
            Assert.That(Bar.gameObject.activeSelf, Is.False);
        }

        private Transform Cross => _view.transform.Find("Aim illegal");

        private Vector2 BallAt => _view.GetComponentsInChildren<SpriteRenderer>()
            .Single(renderer => renderer.sprite.name == "spr_ball")
            .transform.localPosition;

        [Test]
        public void ATapAfterAimingKicksTwoCells()
        {
            StartAiming();

            _controller.Press(null);
            _controller.Tick(0.19f);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            _controller.Release();

            Assert.That(_match.TurnKick.Value.Direction, Is.EqualTo(64));
            Assert.That(_match.TurnKick.Value.Power, Is.Zero);
            Assert.That(_state.BallCarrier, Is.Null);
            Assert.That(_state.BallCell, Is.EqualTo(Cell.Parse("e4")));
            Assert.That(BallAt, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("e4"))));
            Assert.That(Marker.gameObject.activeSelf, Is.False);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            Assert.That(_controller.AimDirection, Is.Null);
        }

        [Test]
        public void HoldingFillsTheBarAndReleasingKicksThatFar()
        {
            StartAiming();

            _controller.Press(null);
            _controller.Tick(0.6f);
            Assert.That(Bar.gameObject.activeSelf, Is.True);
            _controller.Release();

            Assert.That(_match.TurnKick.Value.Power, Is.EqualTo(204));
            // Four cells from c4 toward column f stop at the edge (RULES.md 6.4).
            Assert.That(_state.BallCell, Is.EqualTo(Cell.Parse("f4")));
            Assert.That(Bar.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void AfterTheKickTheOtherPiecesStillMoveButNobodyAimsAgain()
        {
            StartAiming();
            _controller.Press(null);
            _controller.Release();

            Press("d3");
            Press("e4");
            Press("e4");
            Press("e4");

            Assert.That(_state.BallCarrier, Is.SameAs(_state.GetPiece(Team.Home, 3)));
            Assert.That(Marker.gameObject.activeSelf, Is.False);
            Press("c4");
            Assert.That(Shown("spr_highlight_selected"), Is.Zero);

            _controller.FinishTurn();
            Assert.That(_match.Log[0].MovesBeforeKick, Is.Zero);
            Assert.That(_match.Log[0].Moves.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnIllegalKickIsMarkedAndTheReleaseStartsTheMarkerAgain()
        {
            // North from c6 on the kickoff turn reaches the Away goal at any length over 1.
            Press("c4");
            Press("c6");
            Press("c6");
            Press("c6");
            Assert.That(Cross.gameObject.activeSelf, Is.False);
            uint before = _state.ComputeHash();

            _controller.Press(null);
            _controller.Tick(0.19f);
            Assert.That(Cross.gameObject.activeSelf, Is.True);
            _controller.Release();

            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
            Assert.That(_match.TurnKick, Is.Null);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            Assert.That(Marker.gameObject.activeSelf, Is.True);
            _controller.Tick(0.5f);
            Assert.That(_controller.AimDirection, Is.EqualTo(64));
            Assert.That(Cross.gameObject.activeSelf, Is.False);

            _controller.Press(null);
            _controller.Release();
            Assert.That(_match.TurnKick.HasValue, Is.True);
        }

        [Test]
        public void TheMarkerIsCrossedWhereTheFirstCellIsOffThePitch()
        {
            _state.PlacePiece(_state.GetPiece(Team.Home, 4), Cell.Parse("f4"));
            Press("f4");
            Press("f4");
            Assert.That(Cross.gameObject.activeSelf, Is.False);

            _controller.Tick(0.5f);

            Assert.That(Cross.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void ACancelledPressDoesNotKickAndKeepsTheDirection()
        {
            StartAiming();
            _controller.Press(null);
            _controller.Tick(1f);

            _controller.CancelPress();
            _controller.Release();
            _controller.Tick(0.5f);

            Assert.That(_match.TurnKick, Is.Null);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            Assert.That(_controller.AimDirection, Is.EqualTo(64));

            // The next press charges from the start.
            _controller.Press(null);
            _controller.Tick(0.6f);
            _controller.Release();
            Assert.That(_match.TurnKick.Value.Direction, Is.EqualTo(64));
            Assert.That(_match.TurnKick.Value.Power, Is.EqualTo(204));
        }

        [Test]
        public void TheKeepersBarIsLongerThanAnOutfieldPieces()
        {
            StartAiming();
            _controller.Press(null);
            _controller.Tick(0.4f);
            float outfield = Bar.Find("Back").localScale.x;

            _controller.FinishTurn();
            _controller.FinishTurn();
            _state.GiveBall(_state.GetPiece(Team.Home, 0));
            Press("c1");
            Press("c1");
            _controller.Press(null);
            _controller.Tick(0.4f);

            Assert.That(Bar.Find("Back").localScale.x, Is.GreaterThan(outfield));
        }

        [Test]
        public void TheKeepersMarkerTurnsFasterThanAnOutfieldPieces()
        {
            _state.GiveBall(_state.GetPiece(Team.Home, 0));

            Press("c1");
            Press("c1");
            _controller.Tick(0.4f);

            Assert.That(_controller.AimDirection, Is.EqualTo(64));
        }

        [Test]
        public void FinishTurnEndsAiming()
        {
            Press("c4");
            Press("c4");
            _controller.Press(null);
            _controller.Tick(0.5f);

            _controller.FinishTurn();
            _controller.Release();

            Assert.That(_match.Log[0].Kick, Is.Null);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            Assert.That(Marker.gameObject.activeSelf, Is.False);
            Assert.That(_controller.AimDirection, Is.Null);
        }

        // Home carrier on c6 with nobody in the way, not a kickoff turn: a tap kick north is a goal.
        private void SetUpGoalChance()
        {
            _state.IsKickoffTurn = false;
            string[] away = { "a8", "a5", "a6", "f6", "f7" };
            for (int slot = 0; slot < 5; slot++)
                _state.PlacePiece(_state.GetPiece(Team.Away, slot), Cell.Parse(away[slot]));
            _state.PlacePiece(_state.BallCarrier, Cell.Parse("c6"));
        }

        private void TapKickNorth()
        {
            Press("c6");
            _controller.Release();
            Press("c6");
            _controller.Release();
            _controller.Press(null);
            _controller.Release();
        }

        // Replaces AfterAGoalFinishTurnIsIgnoredUntilTheNextPress (KO-023 tap-the-pitch behaviour).
        [Test]
        public void AfterAGoalTheTurnWaitsForStartTurn()
        {
            SetUpGoalChance();

            TapKickNorth();

            Assert.That(_state.HomeScore, Is.EqualTo(1));
            Assert.That(_state.TurnNumber, Is.EqualTo(2));
            Assert.That(_controller.GoalScorer, Is.EqualTo(Team.Home));
            Assert.That(_controller.AwaitingStart, Is.True);
            Assert.That(_controller.CanFinishTurn, Is.False);

            _controller.FinishTurn();
            Assert.That(_state.TurnNumber, Is.EqualTo(2));
            Assert.That(_match.Log.Count, Is.EqualTo(1));

            _controller.StartTurn();
            Assert.That(_controller.AwaitingStart, Is.False);
            Assert.That(_controller.GoalScorer, Is.Null);
            Assert.That(_controller.CanFinishTurn, Is.True);
            Assert.That(_state.TurnNumber, Is.EqualTo(2));
            _controller.FinishTurn();
            Assert.That(_state.TurnNumber, Is.EqualTo(3));
        }

        [Test]
        public void PressesDoNotSelectOrStartAnAimWhileAwaitingStart()
        {
            SetUpGoalChance();
            TapKickNorth();
            int changes = 0;
            _controller.Changed += () => changes++;

            // Away kicks off: its carrier is on the ball cell. Pressing it must do nothing.
            Cell ball = _state.BallCell;
            _controller.Press(ball);
            _controller.Release();
            _controller.Press(ball);
            _controller.Release();
            _controller.Tick(0.5f);

            Assert.That(Shown("spr_highlight_selected"), Is.Zero);
            Assert.That(_controller.AimDirection, Is.Null);
            Assert.That(changes, Is.Zero);
            Assert.That(_controller.AwaitingStart, Is.True);
        }

        [Test]
        public void StartTurnDoesNothingWithoutAGoal()
        {
            int changes = 0;
            _controller.Changed += () => changes++;

            _controller.StartTurn();

            Assert.That(_controller.AwaitingStart, Is.False);
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void StartTurnChangesNoMatchState()
        {
            SetUpGoalChance();
            TapKickNorth();
            byte[] before = _state.ToBytes();

            _controller.StartTurn();

            Assert.That(_state.ToBytes(), Is.EqualTo(before));
            Assert.That(_match.Log.Count, Is.EqualTo(1));
        }

        [Test]
        public void StartTurnRaisesChangedOnce()
        {
            SetUpGoalChance();
            TapKickNorth();
            int changes = 0;
            _controller.Changed += () => changes++;

            _controller.StartTurn();
            _controller.StartTurn();

            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void NotAwaitingAtTheStartOfTheMatch()
        {
            Assert.That(_controller.AwaitingStart, Is.False);
            Assert.That(_controller.CanFinishTurn, Is.True);
        }

        [Test]
        public void ANonGoalKickDoesNotAwaitStart()
        {
            StartAiming();
            _controller.Press(null);
            _controller.Tick(0.19f);
            _controller.Release();

            Assert.That(_match.TurnKick.HasValue, Is.True);
            Assert.That(_controller.AwaitingStart, Is.False);
            Assert.That(_controller.CanFinishTurn, Is.True);
        }

        [Test]
        public void NormalAndHalfTimeFinishTurnsDoNotAwaitStart()
        {
            _controller.FinishTurn();
            Assert.That(_controller.AwaitingStart, Is.False);

            _state.TurnNumber = 20;
            _controller.FinishTurn();
            Assert.That(_state.TurnNumber, Is.EqualTo(21));
            Assert.That(_controller.AwaitingStart, Is.False);
            Assert.That(_controller.CanFinishTurn, Is.True);
        }

        [Test]
        public void AGoalThatEndsTheMatchDoesNotAwaitStart()
        {
            SetUpGoalChance();
            _state.TurnNumber = 40;

            TapKickNorth();

            Assert.That(_state.IsMatchOver, Is.True);
            Assert.That(_controller.GoalScorer, Is.EqualTo(Team.Home));
            Assert.That(_controller.AwaitingStart, Is.False);
            _controller.StartTurn();
            Assert.That(_controller.AwaitingStart, Is.False);
        }

        [Test]
        public void FinishTurnIsIgnoredOnceTheMatchIsOver()
        {
            _state.IsMatchOver = true;

            Assert.That(_controller.CanFinishTurn, Is.False);
            Assert.DoesNotThrow(() => _controller.FinishTurn());
            Assert.That(_match.Log, Is.Empty);
        }

        [Test]
        public void ChangedIsRaisedByPressesAndFinishTurn()
        {
            int changes = 0;
            _controller.Changed += () => changes++;

            Press("c4");
            _controller.FinishTurn();

            Assert.That(changes, Is.EqualTo(2));
            Assert.That(_controller.State, Is.SameAs(_state));
        }

        [Test]
        public void MissingPartsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchController(null, _view));
            Assert.Throws<ArgumentNullException>(() => new MatchController(_match, null));
        }
    }
}
