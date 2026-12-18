using System;

namespace KickOff.Core
{
    /// <summary>Who may aim a kick and how the aim marker turns (RULES.md 5.1). Integers only.</summary>
    public static class Aiming
    {
        /// <summary>
        /// True if the piece may start aiming: the match is on, it has the ball, it is its
        /// team's turn and the team has not kicked. Whether it has moved does not matter.
        /// </summary>
        public static bool CanAim(MatchState state, Piece piece)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (piece == null)
                throw new ArgumentNullException(nameof(piece));

            return !state.IsMatchOver
                && !state.HasKicked
                && state.BallCarrier == piece
                && piece.Team == state.TeamToPlay;
        }

        /// <summary>How long the marker takes for one full circle.</summary>
        public static int PeriodMilliseconds(byte kickAccuracy)
        {
            if (kickAccuracy < 1 || kickAccuracy > 10)
                throw new ArgumentOutOfRangeException(nameof(kickAccuracy), kickAccuracy, "Stat must be 1 to 10.");

            return 1000 + 200 * kickAccuracy;
        }

        /// <summary>
        /// The direction byte the marker points at after turning clockwise from byte 0
        /// (toward row 8) for this long.
        /// </summary>
        public static byte DirectionAt(long elapsedMicroseconds, byte kickAccuracy)
        {
            if (elapsedMicroseconds < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(elapsedMicroseconds), elapsedMicroseconds, "Time cannot be negative.");

            long period = PeriodMilliseconds(kickAccuracy) * 1000L;
            return (byte)(elapsedMicroseconds % period * 256 / period);
        }
    }
}
