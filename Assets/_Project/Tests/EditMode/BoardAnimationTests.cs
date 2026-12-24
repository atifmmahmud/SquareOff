using System.Collections.Generic;
using System.Linq;
using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;

namespace KickOff.Tests.EditMode
{
    public class BoardAnimationTests
    {
        private static AnimPoint P(float x, float y) => new AnimPoint(x, y);

        private static void AssertAt(AnimPoint p, float x, float y)
        {
            Assert.That(p.X, Is.EqualTo(x).Within(1e-4f));
            Assert.That(p.Y, Is.EqualTo(y).Within(1e-4f));
        }

        [Test]
        public void SmoothStepHasFixedEndsAndOnlyRises()
        {
            Assert.That(BoardAnimation.SmoothStep(0f), Is.EqualTo(0f));
            Assert.That(BoardAnimation.SmoothStep(1f), Is.EqualTo(1f));
            Assert.That(BoardAnimation.SmoothStep(0.5f), Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(BoardAnimation.SmoothStep(-3f), Is.EqualTo(0f));
            Assert.That(BoardAnimation.SmoothStep(7f), Is.EqualTo(1f));
            Assert.That(BoardAnimation.SmoothStep(float.NaN), Is.EqualTo(0f));

            float last = 0f;
            for (int i = 1; i <= 100; i++)
            {
                float value = BoardAnimation.SmoothStep(i / 100f);
                Assert.That(value, Is.GreaterThan(last));
                last = value;
            }
        }

        [Test]
        public void SmoothStepMatchesUnitys()
        {
            for (int i = 0; i <= 10; i++)
                Assert.That(BoardAnimation.SmoothStep(i / 10f), Is.EqualTo(Mathf.SmoothStep(0f, 1f, i / 10f)).Within(1e-5f));
        }

        [Test]
        public void PathSamplingStartsMiddleAndEnds()
        {
            var path = new[] { P(0, 0), P(2, 0), P(2, 2) };

            AssertAt(BoardAnimation.Along(path, 0f), 0, 0);
            AssertAt(BoardAnimation.Along(path, 0.25f), 1, 0);
            AssertAt(BoardAnimation.Along(path, 0.5f), 2, 0);
            AssertAt(BoardAnimation.Along(path, 0.75f), 2, 1);
            AssertAt(BoardAnimation.Along(path, 1f), 2, 2);
            AssertAt(BoardAnimation.Sample(path, 1f, 0f), 0, 0);
            AssertAt(BoardAnimation.Sample(path, 1f, 0.5f), 2, 0);
            AssertAt(BoardAnimation.Sample(path, 1f, 5f), 2, 2);
        }

        [Test]
        public void SinglePointAndZeroLengthPathsStayPut()
        {
            AssertAt(BoardAnimation.Along(new[] { P(3, 4) }, 0.5f), 3, 4);
            AssertAt(BoardAnimation.Along(new[] { P(1, 1), P(1, 1) }, 0.5f), 1, 1);
            Assert.Throws<System.ArgumentException>(() => BoardAnimation.Along(new AnimPoint[0], 0.5f));
        }

        [Test]
        public void ZeroLengthMoveStartsNothing()
        {
            var animation = new BoardAnimation(2);
            animation.Start(0, new[] { P(1, 1), P(1, 1) }, 0.2f);
            animation.Start(1, new[] { P(1, 1), P(2, 1) }, 0f);

            Assert.That(animation.IsAnimating, Is.False);
            Assert.That(animation.TryGetPosition(0, out _), Is.False);
        }

        [Test]
        public void TrackRunsThenReturnsToRest()
        {
            var animation = new BoardAnimation(1);
            animation.Start(0, new[] { P(0, 0), P(1, 0) }, 0.2f);

            Assert.That(animation.TryGetPosition(0, out AnimPoint start), Is.True);
            AssertAt(start, 0, 0);
            animation.Advance(0.1f);
            Assert.That(animation.TryGetPosition(0, out AnimPoint middle), Is.True);
            AssertAt(middle, 0.5f, 0);
            animation.Advance(0.1f);
            Assert.That(animation.IsAnimating, Is.False);
            Assert.That(animation.TryGetPosition(0, out _), Is.False);
        }

        [Test]
        public void SettleAndReducedMotionAreInstant()
        {
            var animation = new BoardAnimation(1);
            animation.Start(0, new[] { P(0, 0), P(1, 0) }, 0.2f);
            animation.Settle();
            Assert.That(animation.IsAnimating, Is.False);

            animation.ReducedMotion = true;
            animation.Start(0, new[] { P(0, 0), P(1, 0) }, 0.2f);
            Assert.That(animation.IsAnimating, Is.False);
        }

        [Test]
        public void StartingAgainReplacesTheRunningTrack()
        {
            var animation = new BoardAnimation(1);
            animation.Start(0, new[] { P(0, 0), P(4, 0) }, 0.2f);
            animation.Advance(0.15f);
            animation.Start(0, new[] { P(5, 5), P(6, 5) }, 0.2f);

            animation.TryGetPosition(0, out AnimPoint p);
            AssertAt(p, 5, 5);
        }

        [Test]
        public void DurationsAreShortAndCapped()
        {
            Assert.That(BoardAnimation.PieceDuration(0f), Is.EqualTo(0f));
            Assert.That(BoardAnimation.PieceDuration(1f), Is.InRange(0.15f, 0.3f));
            Assert.That(BoardAnimation.PieceDuration(50f), Is.EqualTo(BoardAnimation.PieceMaxSeconds));
            Assert.That(BoardAnimation.BallDuration(0f), Is.EqualTo(0f));
            Assert.That(BoardAnimation.BallDuration(0.1f), Is.EqualTo(BoardAnimation.BallMinSeconds));
            Assert.That(BoardAnimation.BallDuration(3f), Is.GreaterThan(BoardAnimation.BallMinSeconds));
            Assert.That(BoardAnimation.BallDuration(100f), Is.EqualTo(BoardAnimation.BallMaxSeconds));
        }

        // BoardView integration.

        private BoardView _view;

        [SetUp]
        public void SetUp() => _view = new GameObject("Board").AddComponent<BoardView>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private Vector2 PositionOf(string spriteName) => _view.GetComponentsInChildren<SpriteRenderer>()
            .First(r => r.sprite.name == spriteName).transform.localPosition;

        private static MatchState MovedState(out Cell from)
        {
            var match = new Match(1);
            Piece piece = match.State.GetPiece(Team.Home, 1);
            from = piece.Cell;
            IReadOnlyList<Cell> options = Movement.LegalDestinations(match.State, piece);
            match.Move(new MoveCommand(piece.Team, piece.Slot, options[0]));
            return match.State;
        }

        [Test]
        public void TransitionSlidesThenRestsExactlyOnTheLayout()
        {
            var before = MatchState.NewMatch(1);
            _view.Show(before);
            MatchState after = MovedState(out Cell from);
            Piece moved = after.GetPiece(Team.Home, 1);
            Vector2 target = BoardLayout.CellToWorld(moved.Cell);
            string name = $"{moved.Team} {moved.Slot}";
            Transform piece = _view.transform.Cast<Transform>().First(t => t.name == name);

            _view.Transition(after);
            Assert.That(_view.IsAnimating, Is.True);
            Assert.That((Vector2)piece.localPosition, Is.EqualTo(BoardLayout.CellToWorld(from)));

            _view.Tick(0.05f);
            Assert.That((Vector2)piece.localPosition, Is.Not.EqualTo(target));

            _view.Tick(1f);
            Assert.That(_view.IsAnimating, Is.False);
            Assert.That((Vector2)piece.localPosition, Is.EqualTo(target));
        }

        [Test]
        public void InterruptionSnapsAndConvergesToTheNewLayout()
        {
            _view.Show(MatchState.NewMatch(1));
            MatchState moved = MovedState(out _);
            _view.Transition(moved);
            _view.Tick(0.05f);

            var fresh = MatchState.NewMatch(1);
            _view.Transition(fresh);
            _view.Tick(10f);

            Piece[] pieces = fresh.Pieces.ToArray();
            foreach (Transform t in _view.transform.Cast<Transform>().Where(t => t.name.StartsWith("Home") || t.name.StartsWith("Away")))
            {
                Piece piece = pieces.Single(p => $"{p.Team} {p.Slot}" == t.name);
                Assert.That((Vector2)t.localPosition, Is.EqualTo(BoardLayout.CellToWorld(piece.Cell)));
            }

            Assert.That(PositionOf("spr_ball"), Is.EqualTo(BoardLayout.BallPosition(fresh)));
        }

        [Test]
        public void SettleAndReducedMotionJumpToFinalPositions()
        {
            _view.Show(MatchState.NewMatch(1));
            MatchState moved = MovedState(out _);
            _view.Transition(moved);
            _view.Settle();
            Assert.That(_view.IsAnimating, Is.False);

            _view.Show(MatchState.NewMatch(1));
            _view.ReducedMotion = true;
            _view.Transition(moved);
            Assert.That(_view.IsAnimating, Is.False);
            Piece p = moved.GetPiece(Team.Home, 1);
            Transform t = _view.transform.Cast<Transform>().First(x => x.name == $"{p.Team} {p.Slot}");
            Assert.That((Vector2)t.localPosition, Is.EqualTo(BoardLayout.CellToWorld(p.Cell)));
        }
    }
}
