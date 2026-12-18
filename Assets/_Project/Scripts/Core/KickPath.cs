using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>The cells a kick goes through (RULES.md 6.1 and 6.4).</summary>
    public static class KickPath
    {
        /// <summary>
        /// Up to <paramref name="distance"/> cells outward from the kicker's cell, which is not
        /// one of them. It stops at the edge of the pitch, so it is empty if the first cell is
        /// off the pitch. Who is in the way makes no difference here.
        /// </summary>
        /// <param name="direction">0 toward row 8, 64 toward column f, clockwise (RULES.md 5.1).</param>
        public static IReadOnlyList<Cell> Cells(Cell from, byte direction, int distance)
        {
            if (distance < 1)
                throw new ArgumentOutOfRangeException(nameof(distance), distance, "A kick travels at least 1 cell.");

            // The only floating-point step. No byte gives a value near .5, so every platform
            // rounds to the same integers.
            double angle = direction * Math.PI / 128.0;
            int dx = (int)Math.Round(1000.0 * Math.Sin(angle));
            int dy = (int)Math.Round(1000.0 * Math.Cos(angle));
            int major = Math.Max(Math.Abs(dx), Math.Abs(dy));

            var cells = new List<Cell>();
            for (int i = 1; i <= distance; i++)
            {
                int column = from.Column + Math.Sign(dx) * ((2 * i * Math.Abs(dx) + major) / (2 * major));
                int row = from.Row + Math.Sign(dy) * ((2 * i * Math.Abs(dy) + major) / (2 * major));

                // The path never turns back, so once it is off the pitch it stays off.
                if (column < 0 || column >= Cell.Columns || row < 1 || row > Cell.Rows)
                    break;

                cells.Add(new Cell(column, row));
            }

            return cells.AsReadOnly();
        }
    }
}
