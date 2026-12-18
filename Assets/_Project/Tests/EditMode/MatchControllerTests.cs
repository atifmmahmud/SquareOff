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

            Assert.That(_controller.ReadyKick, Is.Null);
            _controller.Tick(0.5f);
            Assert.That(_controller.AimDirection, Is.EqualTo(128));
            Assert.That(Bar.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ATapAfterAimingLocksTheDirectionAndGivesPowerZero()
        {
            StartAiming();
            uint before = _state.ComputeHash();

            _controller.Press(null);
            _controller.Tick(0.19f);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            _controller.Release();

            Assert.That(_controller.ReadyKick.Value.Direction, Is.EqualTo(64));
            Assert.That(_controller.ReadyKick.Value.Power, Is.Zero);
            Assert.That(Bar.gameObject.activeSelf, Is.True);
            // The ball waits for KO-018.
            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
        }

        [Test]
        public void HoldingFillsTheBarAndReleasingGivesThatPower()
        {
            StartAiming();

            _controller.Press(null);
            _controller.Tick(0.6f);
            Assert.That(Bar.gameObject.activeSelf, Is.True);
            float atFourCells = BarFill;
            _controller.Release();

            Assert.That(_controller.ReadyKick.Value.Direction, Is.EqualTo(64));
            Assert.That(_controller.ReadyKick.Value.Power, Is.EqualTo(204));

            // The kick and its bar stay as they were until the next press.
            _controller.Tick(0.5f);
            _controller.Release();
            _controller.CancelPress();
            Assert.That(_controller.ReadyKick.Value.Power, Is.EqualTo(204));
            Assert.That(BarFill, Is.EqualTo(atFourCells));
        }

        [Test]
        public void ThePressAfterAKickAimsAgainAndItsReleaseDoesNotKick()
        {
            StartAiming();
            _controller.Press(null);
            _controller.Release();

            _controller.Press(null);
            _controller.Release();

            Assert.That(_controller.ReadyKick, Is.Null);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            _controller.Tick(0.5f);
            Assert.That(_controller.AimDirection, Is.EqualTo(128));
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

            Assert.That(_controller.ReadyKick, Is.Null);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            Assert.That(_controller.AimDirection, Is.EqualTo(64));

            // The next press charges from the start.
            _controller.Press(null);
            _controller.Tick(0.6f);
            _controller.Release();
            Assert.That(_controller.ReadyKick.Value.Direction, Is.EqualTo(64));
            Assert.That(_controller.ReadyKick.Value.Power, Is.EqualTo(204));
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

            Assert.That(_controller.ReadyKick, Is.Null);
            Assert.That(Bar.gameObject.activeSelf, Is.False);
            Assert.That(Marker.gameObject.activeSelf, Is.False);
            Assert.That(_controller.AimDirection, Is.Null);
        }

        [Test]
        public void MissingPartsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchController(null, _view));
            Assert.Throws<ArgumentNullException>(() => new MatchController(_match, null));
        }
    }
}
