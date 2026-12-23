using System;
using System.Collections.Generic;
using KickOff.Core;

namespace KickOff.View
{
    /// <summary>What the pointer is over, which decides how the hover is drawn.</summary>
    public enum HoverKind
    {
        None,

        /// <summary>A cell with nothing to do on it.</summary>
        Cell,

        /// <summary>A piece of the team to play that a press would pick up.</summary>
        Piece,

        /// <summary>A cell the selected piece may move to.</summary>
        Destination
    }

    /// <summary>The cell under a desktop pointer and what a press there would do.</summary>
    public readonly struct HoverInfo
    {
        public static readonly HoverInfo None = new HoverInfo(null, HoverKind.None);

        public HoverInfo(Cell? cell, HoverKind kind)
        {
            Cell = cell;
            Kind = kind;
        }

        public Cell? Cell { get; }

        public HoverKind Kind { get; }
    }

    /// <summary>Decides the hover for a pointer position. Plain C#, no UnityEngine. Touch has no hover.</summary>
    public static class HoverResolver
    {
        /// <param name="state">The match as it is now.</param>
        /// <param name="selected">The selected piece, or null.</param>
        /// <param name="destinations">Where the selected piece may move.</param>
        /// <param name="blocked">True while aiming or waiting for Start turn, when a press does not select or move.</param>
        /// <param name="cell">The cell under the pointer, or null if it is off the pitch.</param>
        public static HoverInfo Resolve(
            MatchState state, Piece selected, IReadOnlyList<Cell> destinations, bool blocked, Cell? cell)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (blocked || state.IsMatchOver || !cell.HasValue)
                return HoverInfo.None;

            if (selected != null && destinations != null)
            {
                for (int i = 0; i < destinations.Count; i++)
                {
                    if (destinations[i] == cell.Value)
                        return new HoverInfo(cell, HoverKind.Destination);
                }
            }

            Piece piece = state.PieceAt(cell.Value);
            if (piece != null && (Movement.CanMove(state, piece) || Aiming.CanAim(state, piece)))
                return new HoverInfo(cell, HoverKind.Piece);

            return new HoverInfo(cell, HoverKind.Cell);
        }
    }
}
