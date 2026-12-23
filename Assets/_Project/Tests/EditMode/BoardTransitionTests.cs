using System.Linq;
using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Utils;
using Object = UnityEngine.Object;

namespace KickOff.Tests.EditMode
{
    /// <summary>KO-021 review nits: what <see cref="BoardView.Transition"/> does with a kick path and with a carried ball.</summary>
    public class BoardTransitionTests
    {
        private BoardView _view;
        private Match _match;
        private MatchState _state;

        [SetUp]
        public void SetUp()
        {
            _view = new GameObject("Board").AddComponent<BoardView>();
            _match = new Match(1);
            _state = _match.State;
            _view.Show(_state);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private Vector2 Ball => _view.transform.Find("Ball").localPosition;

        private Vector2 PieceAt(string name) => _view.GetComponentsInChildren<SpriteRenderer>()
            .Single(r => r.name == name).transform.localPosition;

        [Test]
        public void AKickSendsTheBallThroughEveryCellOfItsPathAndLeavesItAtTheEnd()
        {
            // RULES.md 6.1: c4, byte 13, distance 3 is c5, d6, d7, and d7 holds an Away piece that takes the ball.
            Vector2 start = Ball;
            KickResult result = _match.Kick(new KickCommand(13, 153));
            Assert.That(string.Join(" ", result.Path), Is.EqualTo("c5 d6 d7"));

            _view.Transition(_state, result.Path);

            Assert.That(_view.IsAnimating, Is.True);
            Assert.That(Ball, Is.EqualTo(start), "it starts where it was");

            float nearC5 = float.MaxValue;
            float nearD6 = float.MaxValue;
            for (int i = 0; i < 400 && _view.IsAnimating; i++)
            {
                _view.Tick(0.002f);
                nearC5 = Mathf.Min(nearC5, Vector2.Distance(Ball, BoardLayout.CellToWorld(Cell.Parse("c5"))));
                nearD6 = Mathf.Min(nearD6, Vector2.Distance(Ball, BoardLayout.CellToWorld(Cell.Parse("d6"))));
            }

            Assert.That(nearC5, Is.LessThan(0.1f), "a straight line from c4 to d7 would miss c5 by 0.7");
            Assert.That(nearD6, Is.LessThan(0.1f));
            Assert.That(_view.IsAnimating, Is.False);
            Assert.That(Ball, Is.EqualTo(BoardLayout.BallPosition(_state)));
            Assert.That(_state.BallCarrier.Cell, Is.EqualTo(Cell.Parse("d7")));
        }

        [Test]
        public void AKickIsOverInUnderTheBallsMaximumTime()
        {
            KickResult result = _match.Kick(new KickCommand(0, 0));
            _view.Transition(_state, result.Path);

            _view.Tick(BoardAnimation.BallMaxSeconds + 0.01f);

            Assert.That(_view.IsAnimating, Is.False);
            Assert.That(Ball, Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("c6"))));
        }

        [Test]
        public void ACarriedBallMovesWithItsCarrierAtTheSameMomentAndPace()
        {
            _match.Move(new MoveCommand(Team.Home, 4, Cell.Parse("c6")));

            _view.Transition(_state);

            Assert.That(_view.IsAnimating, Is.True);
            for (int i = 0; i < 20 && _view.IsAnimating; i++)
            {
                Assert.That(Ball - PieceAt("Home 4"), Is.EqualTo(BoardLayout.CarriedBallOffset).Using(new Vector2EqualityComparer(0.001f)),
                    $"frame {i}");
                _view.Tick(0.02f);
            }

            _view.Tick(1f);
            Assert.That(Ball - PieceAt("Home 4"), Is.EqualTo(BoardLayout.CarriedBallOffset).Using(new Vector2EqualityComparer(0.001f)));
            Assert.That(PieceAt("Home 4"), Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("c6"))));
        }

        [Test]
        public void TheBadgesRideWithAMovingCarrier()
        {
            Transform badge = _view.transform.Find("Ball carrier");
            _match.Move(new MoveCommand(Team.Home, 4, Cell.Parse("c6")));

            _view.Transition(_state);
            _view.Tick(0.02f);

            Assert.That((Vector2)badge.localPosition, Is.EqualTo(PieceAt("Home 4") + new Vector2(-0.3f, 0.3f)).Using(new Vector2EqualityComparer(0.001f)));
        }
    }
}
