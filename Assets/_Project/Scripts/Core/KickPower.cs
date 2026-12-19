using System;

namespace KickOff.Core
{
    /// <summary>The power bar and the power byte (RULES.md 5.2). Integers only.</summary>
    public static class KickPower
    {
        /// <summary>A press released before this is a tap; from here on the bar shows.</summary>
        public const long TapWindowMicroseconds = 200000;

        /// <summary>How far a tap travels, and where the bar starts.</summary>
        public const int TapCells = 2;

        /// <summary>Bar positions are in millionths of a cell.</summary>
        public const long MicroCellsPerCell = 1000000;

        private const int CellsPerSecond = 5;

        /// <summary>The top of the bar in cells: 3 to 7.</summary>
        public static int CeilingCells(byte shotPower)
        {
            if (shotPower < 1 || shotPower > 10)
                throw new ArgumentOutOfRangeException(nameof(shotPower), shotPower, "Stat must be 1 to 10.");

            return TapCells + (shotPower + 1) / 2;
        }

        /// <summary>
        /// Where the bar is after holding this long: up from 2 cells to the ceiling, down to
        /// zero and up again. It stays at 2 during the tap window.
        /// </summary>
        public static long BarMicroCells(long heldMicroseconds, byte shotPower)
        {
            if (heldMicroseconds < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(heldMicroseconds), heldMicroseconds, "Time cannot be negative.");

            long ceiling = CeilingCells(shotPower) * MicroCellsPerCell;
            long charged = Math.Max(0L, heldMicroseconds - TapWindowMicroseconds);
            // Reduced first so that no hold time can overflow.
            long x = (TapCells * MicroCellsPerCell + charged % (2 * ceiling) * CellsPerSecond) % (2 * ceiling);
            return x <= ceiling ? x : 2 * ceiling - x;
        }

        /// <summary>The power byte of a release after this long: 0 for a tap, else 1 to 255.</summary>
        public static byte PowerAt(long heldMicroseconds, byte shotPower)
        {
            long bar = BarMicroCells(heldMicroseconds, shotPower);
            if (heldMicroseconds < TapWindowMicroseconds)
                return 0;

            // floor(255 * bar / ceiling + 0.5)
            long ceiling = CeilingCells(shotPower) * MicroCellsPerCell;
            long power = (510 * bar + ceiling) / (2 * ceiling);
            return (byte)Math.Min(255L, Math.Max(1L, power));
        }

        /// <summary>How many cells a kick of this power byte travels.</summary>
        public static int DistanceCells(byte power, byte shotPower)
        {
            int ceiling = CeilingCells(shotPower);
            return power == 0 ? TapCells : (power * ceiling + 254) / 255;
        }
    }
}
