using System;
using System.Collections.Generic;
using KickOff.Core;

namespace KickOff.Input
{
    /// <summary>
    /// Which piece is picked up, and what a press means. It changes no match state: a press
    /// on a marked cell returns the move for the caller to apply. Legality comes from
    /// <see cref="Movement"/>.
    /// </summary>
    public sealed class PieceSelection
    {
        private static readonly IReadOnlyList<Cell> NoCells = Array.Empty<Cell>();

        /// <summary>The selected piece, or null.</summary>
        public Piece Selected { get; private set; }

        /// <summary>Where the selected piece may move. Empty if nothing is selected.</summary>
        public IReadOnlyList<Cell> Destinations { get; private set; } = NoCells;

        /// <summary>
        /// A press on a destination of the selected piece returns its move and clears the
        /// selection. A press on another piece that may move selects it. Any other press,
        /// including one on the selected piece, clears the selection.
        /// </summary>
        /// <param name="state">The match as it is now.</param>
        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public MoveCommand? Press(MatchState state, Cell? cell)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            Piece previous = Selected;
            Clear();
            if (!cell.HasValue)
                return null;

            if (previous != null)
            {
                var move = new MoveCommand(previous.Team, previous.Slot, cell.Value);
                if (move.CanApply(state))
                    return move;
            }

            Piece pressed = state.PieceAt(cell.Value);
            if (pressed != null && pressed != previous && Movement.CanMove(state, pressed))
            {
                Selected = pressed;
                Destinations = Movement.LegalDestinations(state, pressed);
            }

            return null;
        }

        public void Clear()
        {
            Selected = null;
            Destinations = NoCells;
        }
    }
}
