using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>The fixed layout of the pitch: goals, zones and kickoff cells (RULES.md 1, 4.1 and 8.2).</summary>
    public static class Board
    {
        private const int FirstGoalColumn = 1;
        private const int LastGoalColumn = 4;

        private static readonly IReadOnlyList<Cell> HomeGoal = Array.AsReadOnly(Cells("b1", "c1", "d1", "e1"));
        private static readonly IReadOnlyList<Cell> AwayGoal = Array.AsReadOnly(Cells("b8", "c8", "d8", "e8"));

        // Indexed by slot: 0 is the goalkeeper, 1 to 4 are the outfield kickoff slots.
        private static readonly Cell[] HomeKickingOff = Cells("c1", "b3", "e3", "d3", "c4");
        private static readonly Cell[] HomeDefending = Cells("c1", "b3", "e3", "c2", "d2");
        private static readonly Cell[] AwayKickingOff = Cells("d8", "e6", "b6", "c6", "d5");
        private static readonly Cell[] AwayDefending = Cells("d8", "e6", "b6", "d7", "c7");

        /// <summary>The 4 cells of the goal this team defends.</summary>
        public static IReadOnlyList<Cell> GoalCells(Team team) => team == Team.Home ? HomeGoal : AwayGoal;

        /// <summary>The team defending the goal this cell is part of, or null if it is not a goal cell.</summary>
        public static Team? GoalOwner(Cell cell)
        {
            if (cell.Column < FirstGoalColumn || cell.Column > LastGoalColumn)
                return null;
            if (cell.Row == 1)
                return Team.Home;
            if (cell.Row == Cell.Rows)
                return Team.Away;
            return null;
        }

        public static bool IsGoalCell(Cell cell) => GoalOwner(cell).HasValue;

        /// <summary>The team's 4 goal cells and the 4 cells directly in front (RULES.md 1.3).</summary>
        public static bool IsInGoalZone(Team team, Cell cell) =>
            cell.Column >= FirstGoalColumn && cell.Column <= LastGoalColumn && IsInKeeperRows(team, cell);

        /// <summary>The team's two end rows, the only place its goalkeeper may stand (RULES.md 4.1).</summary>
        public static bool IsInKeeperRows(Team team, Cell cell) =>
            team == Team.Home ? cell.Row <= 2 : cell.Row >= Cell.Rows - 1;

        /// <summary>Where a piece stands at a kickoff. The kicking team's slot 4 has the ball.</summary>
        /// <param name="team">The piece's team.</param>
        /// <param name="slot">0 for the goalkeeper, 1 to 4 for outfield.</param>
        /// <param name="kickingOff">The team taking the kickoff.</param>
        public static Cell KickoffCell(Team team, int slot, Team kickingOff)
        {
            if (slot < 0 || slot >= MatchState.PiecesPerTeam)
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot must be 0 to 4.");

            if (team == Team.Home)
                return kickingOff == Team.Home ? HomeKickingOff[slot] : HomeDefending[slot];
            return kickingOff == Team.Away ? AwayKickingOff[slot] : AwayDefending[slot];
        }

        private static Cell[] Cells(params string[] names) => Array.ConvertAll(names, Cell.Parse);
    }
}
