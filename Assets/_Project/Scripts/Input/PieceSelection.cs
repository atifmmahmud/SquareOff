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

        /// <summary>True once the selected piece, which has the ball, is aiming a kick.</summary>
        public bool IsAiming { get; private set; }

        /// <summary>
        /// A press on a destination of the selected piece returns its move and clears the
        /// selection. A press on another piece that may move or aim selects it. A second press
        /// on a selected piece that may aim starts aiming. Any other press, including one on
        /// any other selected piece, clears the selection. While aiming, presses are ignored:
        /// there is nothing to move or select until <see cref="Clear"/>.
        /// </summary>
        /// <param name="state">The match as it is now.</param>
        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public MoveCommand? Press(MatchState state, Cell? cell)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (IsAiming)
                return null;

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
            if (pressed == null)
                return null;

            if (pressed == previous)
            {
                if (Aiming.CanAim(state, pressed))
                {
                    Selected = pressed;
                    IsAiming = true;
                }
            }
            else if (Movement.CanMove(state, pressed) || Aiming.CanAim(state, pressed))
            {
                // A carrier that has moved is selectable so that it can aim; it has no destinations.
                Selected = pressed;
                Destinations = Movement.LegalDestinations(state, pressed);
            }

            return null;
        }

        public void Clear()
        {
            Selected = null;
            Destinations = NoCells;
            IsAiming = false;
        }
    }
}
