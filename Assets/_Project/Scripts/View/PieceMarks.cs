using System;
using KickOff.Core;

namespace KickOff.View
{
    /// <summary>How one piece reads on the board. Presentation only: the rules never look at it.</summary>
    public readonly struct PieceMark
    {
        public PieceMark(bool done, bool carriesBall)
        {
            Done = done;
            CarriesBall = carriesBall;
        }

        /// <summary>
        /// The piece has used its turn: it has moved, or it is the piece that kicked (RULES.md 3.1).
        /// Drawn dimmed with a check badge, so it is never told by colour alone.
        /// </summary>
        public bool Done { get; }

        /// <summary>The piece has the ball. Drawn with a diamond badge, not the goalkeeper's ring.</summary>
        public bool CarriesBall { get; }
    }

    /// <summary>Works out each piece's <see cref="PieceMark"/> from the match. Plain C#, no UnityEngine.</summary>
    public static class PieceMarks
    {
        /// <summary>One mark per piece, in the order of <see cref="MatchState.Pieces"/>.</summary>
        public static PieceMark[] Compute(MatchState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            var marks = new PieceMark[MatchState.PieceCount];
            for (int i = 0; i < marks.Length; i++)
            {
                Piece piece = state.Pieces[i];
                // The flags reset when the turn changes, so only the team to play can be done.
                bool done = !state.IsMatchOver && (piece.HasMoved || state.Kicker == piece);
                marks[i] = new PieceMark(done, state.BallCarrier == piece);
            }

            return marks;
        }
    }
}
