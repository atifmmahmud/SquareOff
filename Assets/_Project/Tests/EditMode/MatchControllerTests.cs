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
        private MatchState _state;
        private MatchController _controller;

        [SetUp]
        public void SetUp()
        {
            _view = new GameObject("Board").AddComponent<BoardView>();
            _state = MatchState.NewMatch(1);
            _controller = new MatchController(_state, _view);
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
        public void MissingPartsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => new MatchController(null, _view));
            Assert.Throws<ArgumentNullException>(() => new MatchController(_state, null));
        }
    }
}
