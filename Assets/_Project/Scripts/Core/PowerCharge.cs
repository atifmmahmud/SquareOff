using System;

namespace KickOff.Core
{
    /// <summary>
    /// The power bar of one press being held. Like <see cref="AimSpin"/> it is not match
    /// state: only the power byte reaches the match, in a <see cref="KickCommand"/>.
    /// </summary>
    public sealed class PowerCharge
    {
        private readonly byte _shotPower;
        private long _heldMicroseconds;

        public PowerCharge(byte shotPower)
        {
            CeilingCells = KickPower.CeilingCells(shotPower);
            _shotPower = shotPower;
        }

        public int CeilingCells { get; }

        /// <summary>False during the tap window, when there is no bar.</summary>
        public bool IsCharging => _heldMicroseconds >= KickPower.TapWindowMicroseconds;

        public long BarMicroCells => KickPower.BarMicroCells(_heldMicroseconds, _shotPower);

        /// <summary>The power byte if the press were released now.</summary>
        public byte Power => KickPower.PowerAt(_heldMicroseconds, _shotPower);

        /// <summary>Holds the press for this much longer.</summary>
        public void Advance(long microseconds)
        {
            if (microseconds < 0)
                throw new ArgumentOutOfRangeException(nameof(microseconds), microseconds, "Time cannot be negative.");

            _heldMicroseconds += Math.Min(microseconds, long.MaxValue - _heldMicroseconds);
        }
    }
}
