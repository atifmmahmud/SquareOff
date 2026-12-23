using System;
using KickOff.Core;

namespace KickOff.View
{
    /// <summary>
    /// Whether the team to play can still start a kick right now. Used only for cosmetic cues (the
    /// pass reminder and the blinking ball). It reads the state and changes nothing. Plain C#.
    /// </summary>
    public static class KickAvailability
    {
        /// <summary>
        /// True if the team to play has a ball carrier, has not kicked this turn, is not waiting for
        /// Start turn, is not already aiming, and the match is not over.
        /// </summary>
        public static bool IsAvailable(MatchState state, bool awaitingStart, bool aiming)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            Piece carrier = state.BallCarrier;
            return !state.IsMatchOver
                && !awaitingStart
                && !aiming
                && !state.HasKicked
                && carrier != null
                && carrier.Team == state.TeamToPlay;
        }
    }
}
