using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>
    /// One square of the 6 x 8 pitch, named a1 to f8 (RULES.md 1.1).
    /// Every value is on the pitch, and default(Cell) is a1 (byte 0).
    /// Use Cell? where there may be no cell.
    /// </summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public const int Columns = 6;
        public const int Rows = 8;
        public const int Count = Columns * Rows;

        private const char FirstColumnName = 'a';
        private const char FirstRowName = '1';

        private readonly byte _index;

        /// <param name="column">0 (a) to 5 (f).</param>
        /// <param name="row">1 to 8, as written in the cell's name.</param>
        public Cell(int column, int row)
        {
            if (column < 0 || column >= Columns)
                throw new ArgumentOutOfRangeException(nameof(column), column, "Column must be 0 to 5.");
            if (row < 1 || row > Rows)
                throw new ArgumentOutOfRangeException(nameof(row), row, "Row must be 1 to 8.");

            _index = (byte)((row - 1) * Columns + column);
        }

        /// <summary>0 (a) to 5 (f).</summary>
        public int Column => _index % Columns;

        /// <summary>1 to 8.</summary>
        public int Row => _index / Columns + 1;

        /// <summary>The cell for a byte of (row - 1) * 6 + column, 0 to 47.</summary>
        public static Cell FromByte(byte value)
        {
            if (value >= Count)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Cell byte must be 0 to 47.");

            return new Cell(value % Columns, value / Columns + 1);
        }

        public byte ToByte() => _index;

        /// <summary>Reads a name from "a1" to "f8": lower case, with no surrounding spaces.</summary>
        public static Cell Parse(string name)
        {
            if (name == null)
                throw new ArgumentNullException(nameof(name));

            if (name.Length == 2)
            {
                int column = name[0] - FirstColumnName;
                int row = name[1] - FirstRowName + 1;
                if (column >= 0 && column < Columns && row >= 1 && row <= Rows)
                    return new Cell(column, row);
            }

            throw new FormatException($"'{name}' is not a cell name from a1 to f8.");
        }

        public override string ToString() => $"{(char)(FirstColumnName + Column)}{Row}";

        /// <summary>True if the other cell is one step away in any of 8 directions. A cell is not adjacent to itself.</summary>
        public bool IsAdjacentTo(Cell other) =>
            this != other && Math.Abs(Column - other.Column) <= 1 && Math.Abs(Row - other.Row) <= 1;

        /// <summary>The 3 to 8 adjacent cells on the pitch, in ascending byte order.</summary>
        public IReadOnlyList<Cell> Neighbours()
        {
            var neighbours = new List<Cell>(8);
            for (int row = Math.Max(1, Row - 1); row <= Math.Min(Rows, Row + 1); row++)
            {
                for (int column = Math.Max(0, Column - 1); column <= Math.Min(Columns - 1, Column + 1); column++)
                {
                    var cell = new Cell(column, row);
                    if (cell != this)
                        neighbours.Add(cell);
                }
            }

            return neighbours;
        }

        public bool Equals(Cell other) => _index == other._index;

        public override bool Equals(object obj) => obj is Cell other && Equals(other);

        public override int GetHashCode() => _index;

        public static bool operator ==(Cell left, Cell right) => left.Equals(right);

        public static bool operator !=(Cell left, Cell right) => !left.Equals(right);
    }
}
