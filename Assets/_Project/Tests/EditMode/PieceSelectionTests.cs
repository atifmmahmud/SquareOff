using System;
using KickOff.Core;
using KickOff.Input;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class PieceSelectionTests
    {
        private MatchState _state;
        private PieceSelection _selection;

        [SetUp]
        public void SetUp()
        {
            _state = MatchState.NewMatch(1);
            _selection = new PieceSelection();
        }

        private MoveCommand? Press(string cell) => _selection.Press(_state, Cell.Parse(cell));

        [Test]
        public void PressingAPieceOfTheTeamToPlaySelectsItWithCoresDestinations()
        {
            Assert.That(Press("c4"), Is.Null);

            Piece carrier = _state.GetPiece(Team.Home, 4);
            Assert.That(_selection.Selected, Is.SameAs(carrier));
            Assert.That(_selection.Destinations, Is.EqualTo(Movement.LegalDestinations(_state, carrier)));
        }

        [Test]
        public void PressingADestinationReturnsTheMoveWithoutApplyingIt()
        {
            uint before = _state.ComputeHash();
            Press("c4");

            MoveCommand? move = Press("c6");

            Assert.That(move.HasValue, Is.True);
            Assert.That(move.Value.Slot, Is.EqualTo(4));
            Assert.That(move.Value.Destination, Is.EqualTo(Cell.Parse("c6")));
            Assert.That(_state.ComputeHash(), Is.EqualTo(before));
            Assert.That(_selection.Selected, Is.Null);
            Assert.That(_selection.Destinations, Is.Empty);
        }

        [Test]
        public void PressingAnotherMovablePieceSwitchesToIt()
        {
            Press("c4");
            Press("b3");

            Assert.That(_selection.Selected, Is.SameAs(_state.GetPiece(Team.Home, 1)));
        }

        // One row past its reach, an opponent, an empty cell.
        [TestCase("c7")]
        [TestCase("d8")]
        [TestCase("a1")]
        public void AnyOtherPressClearsTheSelection(string cell)
        {
            Press("c4");

            Assert.That(Press(cell), Is.Null);
            Assert.That(_selection.Selected, Is.Null);
            Assert.That(_selection.Destinations, Is.Empty);
        }

        [Test]
        public void PressingOffThePitchClearsTheSelection()
        {
            Press("c4");

            Assert.That(_selection.Press(_state, null), Is.Null);
            Assert.That(_selection.Selected, Is.Null);
        }

        [Test]
        public void TheOtherTeamAndAPieceThatHasMovedCannotBeSelected()
        {
            Press("d8");
            Assert.That(_selection.Selected, Is.Null);

            Press("b3");
            Press("b4").Value.Apply(_state);
            Press("b4");

            Assert.That(_selection.Selected, Is.Null);
        }

        [Test]
        public void ASecondPressOnTheCarrierStartsAiming()
        {
            Press("c4");
            Assert.That(_selection.IsAiming, Is.False);

            Assert.That(Press("c4"), Is.Null);

            Assert.That(_selection.IsAiming, Is.True);
            Assert.That(_selection.Selected, Is.SameAs(_state.BallCarrier));
            Assert.That(_selection.Destinations, Is.Empty);
        }

        [Test]
        public void ACarrierThatHasMovedIsTappedTwiceToAim()
        {
            Press("c4");
            Press("c6").Value.Apply(_state);

            Press("c6");
            Assert.That(_selection.Selected, Is.SameAs(_state.BallCarrier));
            Assert.That(_selection.Destinations, Is.Empty);
            Assert.That(_selection.IsAiming, Is.False);

            Press("c6");
            Assert.That(_selection.IsAiming, Is.True);
        }

        [Test]
        public void ASecondPressOnAPieceWithoutTheBallDeselectsIt()
        {
            Press("b3");
            Press("b3");

            Assert.That(_selection.Selected, Is.Null);
            Assert.That(_selection.IsAiming, Is.False);
        }

        [Test]
        public void WhileAimingPressesDoNothingUntilCleared()
        {
            Press("c4");
            Press("c4");

            Assert.That(Press("c6"), Is.Null);
            Press("b3");
            Assert.That(_selection.Selected, Is.SameAs(_state.BallCarrier));
            Assert.That(_selection.IsAiming, Is.True);

            _selection.Clear();
            Assert.That(_selection.IsAiming, Is.False);
            Press("b3");
            Assert.That(_selection.Selected, Is.Not.Null);
        }

        [Test]
        public void NoStateThrows()
        {
            Assert.Throws<ArgumentNullException>(() => _selection.Press(null, null));
        }
    }
}
