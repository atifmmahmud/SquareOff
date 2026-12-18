using System;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class CellTests
    {
        [Test]
        public void AllCells_RoundTripThroughByteNameAndCoordinates()
        {
            int value = 0;
            for (int row = 1; row <= 8; row++)
            {
                foreach (char letter in "abcdef")
                {
                    string name = $"{letter}{row}";
                    Cell cell = Cell.Parse(name);

                    Assert.AreEqual(name, cell.ToString());
                    Assert.AreEqual((byte)value, cell.ToByte(), name);
                    Assert.AreEqual(cell, Cell.FromByte((byte)value), name);
                    Assert.AreEqual(letter - 'a', cell.Column, name);
                    Assert.AreEqual(row, cell.Row, name);
                    Assert.AreEqual(cell, new Cell(cell.Column, cell.Row), name);
                    value++;
                }
            }

            Assert.AreEqual(Cell.Count, value);
        }

        [TestCase("a1", 0)]
        [TestCase("f1", 5)]
        [TestCase("a2", 6)]
        [TestCase("b4", 19)]
        [TestCase("c4", 20)]
        [TestCase("f8", 47)]
        public void Parse_GivesTheByteInTheRules(string name, int expected)
        {
            Assert.AreEqual(expected, Cell.Parse(name).ToByte());
        }

        [TestCase("")]
        [TestCase("a")]
        [TestCase("a10")]
        [TestCase("a01")]
        [TestCase(" a1")]
        [TestCase("a1 ")]
        [TestCase("A1")]
        [TestCase("g1")]
        [TestCase("`1")]
        [TestCase("a0")]
        [TestCase("a9")]
        [TestCase("1a")]
        public void Parse_InvalidName_Throws(string name)
        {
            Assert.Throws<FormatException>(() => Cell.Parse(name));
        }

        [Test]
        public void Parse_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Cell.Parse(null));
        }

        [TestCase(48)]
        [TestCase(255)]
        public void FromByte_OffThePitch_Throws(int value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Cell.FromByte((byte)value));
        }

        [TestCase(-1, 1)]
        [TestCase(6, 1)]
        [TestCase(0, 0)]
        [TestCase(0, 9)]
        public void Constructor_OffThePitch_Throws(int column, int row)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Cell(column, row));
        }

        [Test]
        public void Default_IsA1()
        {
            Assert.AreEqual(Cell.Parse("a1"), default(Cell));
        }

        [Test]
        public void Equality_ComparesByValue()
        {
            Cell cell = Cell.Parse("c4");
            Cell same = Cell.FromByte(20);
            Cell other = Cell.Parse("c5");

            Assert.IsTrue(cell == same);
            Assert.IsFalse(cell != same);
            Assert.IsFalse(cell == other);
            Assert.IsTrue(cell != other);
            Assert.IsTrue(cell.Equals((object)same));
            Assert.IsFalse(cell.Equals((object)other));
            Assert.IsFalse(cell.Equals(null));
            Assert.IsFalse(cell.Equals("c4"));
            Assert.AreEqual(cell.GetHashCode(), same.GetHashCode());
        }

        // Expected neighbours are listed in ascending byte order.
        [TestCase("c4", "b3 c3 d3 b4 d4 b5 c5 d5")]
        [TestCase("a1", "b1 a2 b2")]
        [TestCase("f1", "e1 e2 f2")]
        [TestCase("a8", "a7 b7 b8")]
        [TestCase("f8", "e7 f7 e8")]
        [TestCase("a4", "a3 b3 b4 a5 b5")]
        [TestCase("f4", "e3 f3 e4 e5 f5")]
        [TestCase("c1", "b1 d1 b2 c2 d2")]
        [TestCase("c8", "b7 c7 d7 b8 d8")]
        public void Neighbours_AreTheSurroundingCellsOnThePitch(string name, string expected)
        {
            var actual = Cell.Parse(name).Neighbours().Select(cell => cell.ToString());

            CollectionAssert.AreEqual(expected.Split(' '), actual);
        }

        [TestCase("c4", "d5", true)]
        [TestCase("c4", "c3", true)]
        [TestCase("c4", "c4", false)]
        [TestCase("c4", "c6", false)]
        [TestCase("c4", "e4", false)]
        [TestCase("f1", "a2", false)]
        public void IsAdjacentTo_MeansOneStepAway(string from, string to, bool expected)
        {
            Assert.AreEqual(expected, Cell.Parse(from).IsAdjacentTo(Cell.Parse(to)));
        }
    }
}
