using KickOff.Core;
using UnityEngine;

namespace KickOff.View
{
    /// <summary>
    /// Where things go in the world (docs/art/STYLE.md): one cell is one unit, the pitch is
    /// centred on the origin, a1 is bottom left and row 1, Home's end, is at the bottom.
    /// </summary>
    public static class BoardLayout
    {
        public const float Width = Cell.Columns;
        public const float Height = Cell.Rows;

        /// <summary>Where a carried ball sits relative to its carrier, so the piece stays readable.</summary>
        public static readonly Vector2 CarriedBallOffset = new Vector2(0.28f, -0.28f);

        /// <summary>The centre of the cell.</summary>
        public static Vector2 CellToWorld(Cell cell) =>
            new Vector2(cell.Column + 0.5f - Width / 2f, cell.Row - 0.5f - Height / 2f);

        /// <summary>The ball beside its carrier, or at the centre of its cell when loose.</summary>
        public static Vector2 BallPosition(MatchState state) =>
            state.BallCarrier == null
                ? CellToWorld(state.BallCell)
                : CellToWorld(state.BallCell) + CarriedBallOffset;
    }
}
