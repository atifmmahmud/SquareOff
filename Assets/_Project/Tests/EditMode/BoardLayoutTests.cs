using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;

namespace KickOff.Tests.EditMode
{
    public class BoardLayoutTests
    {
        [TestCase("a1", -2.5f, -3.5f)]
        [TestCase("f1", 2.5f, -3.5f)]
        [TestCase("a8", -2.5f, 3.5f)]
        [TestCase("f8", 2.5f, 3.5f)]
        [TestCase("c4", -0.5f, -0.5f)]
        [TestCase("d5", 0.5f, 0.5f)]
        public void CellToWorldCentresThePitchWithRow1AtTheBottom(string cell, float x, float y)
        {
            Assert.That(BoardLayout.CellToWorld(Cell.Parse(cell)), Is.EqualTo(new Vector2(x, y)));
        }

        [Test]
        public void CarriedBallSitsBesideItsCarrier()
        {
            MatchState state = MatchState.NewMatch(1);

            Assert.That(BoardLayout.BallPosition(state),
                Is.EqualTo(BoardLayout.CellToWorld(state.BallCarrier.Cell) + new Vector2(0.28f, -0.28f)));
        }

        [Test]
        public void LooseBallSitsAtTheCellCentre()
        {
            // No public way to loosen the ball yet, so edit the serialised form.
            byte[] bytes = MatchState.NewMatch(1).ToBytes();
            const int carrierAt = 10;
            bytes[carrierAt] = 255;
            bytes[carrierAt + 1] = Cell.Parse("a5").ToByte();

            Assert.That(BoardLayout.BallPosition(MatchState.FromBytes(bytes)),
                Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("a5"))));
        }
    }
}
