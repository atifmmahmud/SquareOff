using System;

namespace KickOff.Core
{
    /// <summary>
    /// The turn's kick as the player input it (RULES.md 5): a direction byte and a power byte.
    /// The kicker is whoever has the ball when the kick is applied.
    /// </summary>
    public readonly struct KickCommand
    {
        public KickCommand(byte direction, byte power)
        {
            Direction = direction;
            Power = power;
        }

        /// <summary>0 toward row 8, 64 toward column f, clockwise (RULES.md 5.1).</summary>
        public byte Direction { get; }

        /// <summary>0 for a tap, 1 to 255 for a charged kick (RULES.md 5.2).</summary>
        public byte Power { get; }

        // KO-018: check legality (RULES.md 6.2 and 8.3), record the kicker and fly the ball.
        internal void Apply(MatchState state) =>
            throw new NotSupportedException("Kicks cannot be applied yet (KO-018).");
    }
}
