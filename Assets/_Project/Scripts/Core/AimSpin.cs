using System;

namespace KickOff.Core
{
    /// <summary>
    /// The aim marker of one kick being lined up. It is not match state: only the direction
    /// byte of a finished kick reaches the match, in a <see cref="KickCommand"/>.
    /// </summary>
    public sealed class AimSpin
    {
        private readonly byte _kickAccuracy;
        private readonly long _periodMicroseconds;
        private long _elapsedMicroseconds;

        /// <summary>A marker at byte 0.</summary>
        public AimSpin(byte kickAccuracy)
        {
            _periodMicroseconds = Aiming.PeriodMilliseconds(kickAccuracy) * 1000L;
            _kickAccuracy = kickAccuracy;
        }

        public byte Direction => Aiming.DirectionAt(_elapsedMicroseconds, _kickAccuracy);

        /// <summary>While locked the marker stays where it is.</summary>
        public bool IsLocked { get; private set; }

        public void Lock() => IsLocked = true;

        public void Unlock() => IsLocked = false;

        /// <summary>Turns the marker on by this much time, unless it is locked.</summary>
        public void Advance(long microseconds)
        {
            if (microseconds < 0)
                throw new ArgumentOutOfRangeException(nameof(microseconds), microseconds, "Time cannot be negative.");

            if (!IsLocked)
                _elapsedMicroseconds =
                    (_elapsedMicroseconds + microseconds % _periodMicroseconds) % _periodMicroseconds;
        }
    }
}
