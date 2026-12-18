using System;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class BoardTests
    {
        private static Cell[] AllCells() =>
            Enumerable.Range(0, Cell.Count).Select(i => Cell.FromByte((byte)i)).ToArray();

        private static string[] Names(Func<Cell, bool> predicate) =>
            AllCells().Where(predicate).Select(c => c.ToString()).ToArray();

        [Test]
        public void GoalCells_AreBToEOnTheEndRows()
        {
            CollectionAssert.AreEqual(
                new[] { "b1", "c1", "d1", "e1" }, Board.GoalCells(Team.Home).Select(c => c.ToString()));
            CollectionAssert.AreEqual(
                new[] { "b8", "c8", "d8", "e8" }, Board.GoalCells(Team.Away).Select(c => c.ToString()));
        }

        [Test]
        public void GoalOwner_AgreesWithGoalCellsOnEveryCell()
        {
            foreach (Cell cell in AllCells())
            {
                Team? expected = Board.GoalCells(Team.Home).Contains(cell) ? Team.Home
                    : Board.GoalCells(Team.Away).Contains(cell) ? Team.Away
                    : (Team?)null;

                Assert.AreEqual(expected, Board.GoalOwner(cell), cell.ToString());
                Assert.AreEqual(expected.HasValue, Board.IsGoalCell(cell), cell.ToString());
            }

            Assert.AreEqual(40, AllCells().Count(c => !Board.IsGoalCell(c)));
        }

        [TestCase("a1")]
        [TestCase("f1")]
        [TestCase("a8")]
        [TestCase("f8")]
        [TestCase("b2")]
        [TestCase("e7")]
        public void CornersAndCellsBesideTheGoals_AreNotGoalCells(string name)
        {
            Assert.IsNull(Board.GoalOwner(Cell.Parse(name)));
        }

        [Test]
        public void GoalZone_IsTheGoalCellsAndTheRowInFront()
        {
            CollectionAssert.AreEqual(
                new[] { "b1", "c1", "d1", "e1", "b2", "c2", "d2", "e2" },
                Names(c => Board.IsInGoalZone(Team.Home, c)));
            CollectionAssert.AreEqual(
                new[] { "b7", "c7", "d7", "e7", "b8", "c8", "d8", "e8" },
                Names(c => Board.IsInGoalZone(Team.Away, c)));
        }

        [TestCase(Team.Home, "a2", true)]
        [TestCase(Team.Home, "a3", false)]
        [TestCase(Team.Home, "c8", false)]
        [TestCase(Team.Away, "f7", true)]
        [TestCase(Team.Away, "f6", false)]
        [TestCase(Team.Away, "c1", false)]
        public void KeeperRows_AreTheTeamsTwoEndRows(Team team, string name, bool expected)
        {
            Assert.AreEqual(expected, Board.IsInKeeperRows(team, Cell.Parse(name)));
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void KickoffCell_InvalidSlot_Throws(int slot)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Board.KickoffCell(Team.Home, slot, Team.Home));
        }
    }
}
