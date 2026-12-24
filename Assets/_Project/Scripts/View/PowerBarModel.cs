using System;
using KickOff.Core;

namespace KickOff.View
{
    /// <summary>
    /// What the power bar shows, worked out from the Core numbers. No UnityEngine, so it is unit-tested.
    /// The length of the bar is the ceiling (RULES.md 5.2), so a stronger kicker has a longer bar.
    /// The "top band" is the last cell of the bar. It is decoration: it only marks where the bar is at
    /// full power, and no rule reads it.
    /// </summary>
    public sealed class PowerBarModel
    {
        /// <summary>Cells in the top band, counted down from the ceiling.</summary>
        public const int TopBandCells = 1;

        private readonly byte _shotPower;

        /// <param name="shotPower">The kicker's Shot Power, 1 to 10.</param>
        /// <param name="power">The power byte if released now, from <see cref="PowerCharge.Power"/>.</param>
        /// <param name="barMicroCells">The bar position, from <see cref="PowerCharge.BarMicroCells"/>.</param>
        public PowerBarModel(byte shotPower, byte power, long barMicroCells)
        {
            if (barMicroCells < 0)
                throw new ArgumentOutOfRangeException(nameof(barMicroCells), barMicroCells, "Bar cannot be negative.");

            _shotPower = shotPower;
            CeilingCells = KickPower.CeilingCells(shotPower);
            Power = power;
            FillCells = Math.Min(barMicroCells, CeilingCells * KickPower.MicroCellsPerCell)
                / (float)KickPower.MicroCellsPerCell;
        }

        /// <summary>The length of the whole bar in cells: 3 to 7.</summary>
        public int CeilingCells { get; }

        public byte Power { get; }

        /// <summary>How full the bar is, in cells.</summary>
        public float FillCells { get; }

        /// <summary>How full the bar is, 0 to 1.</summary>
        public float FillFraction => FillCells / CeilingCells;

        /// <summary>Where the marks between cells go, in cells from the left end: 1 to ceiling - 1.</summary>
        public int TickCount => CeilingCells - 1;

        public float TickCell(int index)
        {
            if (index < 0 || index >= TickCount)
                throw new ArgumentOutOfRangeException(nameof(index), index, "No such tick.");

            return index + 1;
        }

        /// <summary>Where the top band starts, in cells from the left end.</summary>
        public float TopBandStartCell => CeilingCells - TopBandCells;

        /// <summary>Where the top band ends: the end of the bar.</summary>
        public float TopBandEndCell => CeilingCells;

        /// <summary>True while the bar is inside the top band.</summary>
        public bool InTopBand => FillCells >= TopBandStartCell;

        /// <summary>How far a kick released now travels, by the rules.</summary>
        public int DistanceCells => KickPower.DistanceCells(Power, _shotPower);

        public string CeilingLabel => "max " + CeilingCells;

        /// <summary>The text beside the bar: what a release does now, and the most this kicker can do.</summary>
        public string Label => "kick " + DistanceCells + " / " + CeilingLabel;
    }
}
