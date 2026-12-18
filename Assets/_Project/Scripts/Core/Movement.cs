using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>Which pieces may move and where (RULES.md 1.2, 2.2, 3.1, 3.2 and 4.1).</summary>
    public static class Movement
    {
        /// <summary>
        /// True if the piece still has its move: the match is on, it is its team's turn,
        /// and it has neither moved nor kicked this turn (RULES.md 3.1).
        /// It may still have nowhere to go.
        /// </summary>
        public static bool CanMove(MatchState state, Piece piece)
        {
            Require(state, piece);

            return !state.IsMatchOver
                && piece.Team == state.TeamToPlay
                && !piece.HasMoved
                && state.Kicker != piece;
        }

        /// <summary>True if the piece may move to the cell now.</summary>
        public static bool IsLegalMove(MatchState state, Piece piece, Cell destination) =>
            CanMove(state, piece) && CanReach(state, piece, destination);

        /// <summary>Every cell the piece may move to now, in ascending byte order. Empty if it cannot move.</summary>
        public static IReadOnlyList<Cell> LegalDestinations(MatchState state, Piece piece)
        {
            var destinations = new List<Cell>();
            if (!CanMove(state, piece))
                return destinations;

            for (byte value = 0; value < Cell.Count; value++)
            {
                Cell cell = Cell.FromByte(value);
                if (CanReach(state, piece, cell))
                    destinations.Add(cell);
            }

            return destinations;
        }

        // Only the destination matters: pieces jump over pieces and the loose ball.
        private static bool CanReach(MatchState state, Piece piece, Cell destination)
        {
            // The piece's own cell is occupied, so this also rejects staying put.
            if (state.PieceAt(destination) != null)
                return false;
            if (Math.Abs(destination.Column - piece.Cell.Column) > piece.Stats.MaxSideMovement)
                return false;
            if (Math.Abs(destination.Row - piece.Cell.Row) > piece.Stats.MaxForwardMovement)
                return false;

            if (piece.IsGoalkeeper)
                return Board.IsInKeeperRows(piece.Team, destination);
            return !Board.IsGoalCell(destination);
        }

        private static void Require(MatchState state, Piece piece)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (piece == null)
                throw new ArgumentNullException(nameof(piece));
            if (state.GetPiece(piece.Team, piece.Slot) != piece)
                throw new ArgumentException("The piece is not part of this match.", nameof(piece));
        }
    }
}
