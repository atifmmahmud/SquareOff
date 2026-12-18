using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>
    /// Everything one team did in one turn: its moves in order and at most one kick, with the
    /// kick's place among the moves (RULES.md 3.1). It cannot change once made. Whether it is
    /// legal depends on the match it is applied to: see <see cref="Match.Apply"/>.
    /// </summary>
    public sealed class TurnBatch
    {
        /// <summary>A turn with no kick. The list may be empty.</summary>
        public TurnBatch(IEnumerable<MoveCommand> moves)
        {
            if (moves == null)
                throw new ArgumentNullException(nameof(moves));

            var copy = new List<MoveCommand>(moves);
            if (copy.Count > MatchState.PiecesPerTeam)
                throw new ArgumentException("A team has only 5 pieces to move.", nameof(moves));

            Moves = copy.AsReadOnly();
        }

        /// <summary>A turn with a kick.</summary>
        /// <param name="moves">The turn's moves in order.</param>
        /// <param name="kick">The turn's kick.</param>
        /// <param name="movesBeforeKick">How many of the moves come before the kick: 0 to all of them.</param>
        public TurnBatch(IEnumerable<MoveCommand> moves, KickCommand kick, int movesBeforeKick)
            : this(moves)
        {
            if (movesBeforeKick < 0 || movesBeforeKick > Moves.Count)
                throw new ArgumentOutOfRangeException(
                    nameof(movesBeforeKick), movesBeforeKick, "The kick must be among the moves.");

            Kick = kick;
            MovesBeforeKick = movesBeforeKick;
        }

        public IReadOnlyList<MoveCommand> Moves { get; }

        /// <summary>Null if the team did not kick.</summary>
        public KickCommand? Kick { get; }

        /// <summary>The kick comes after this many moves. 0 if there is no kick.</summary>
        public int MovesBeforeKick { get; }
    }
}
