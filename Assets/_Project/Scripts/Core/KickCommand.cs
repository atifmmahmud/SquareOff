using System;
using System.Collections.Generic;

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

        /// <summary>
        /// True if the team to play has the ball and has not kicked, and this kick is not
        /// illegal (RULES.md 6.2 and 8.3).
        /// </summary>
        public bool CanApply(MatchState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            Piece kicker = state.BallCarrier;
            if (kicker == null || !Aiming.CanAim(state, kicker))
                return false;

            IReadOnlyList<Cell> path = PathOf(kicker);
            if (path.Count == 0)
                return false;

            // No goal from the kickoff turn, whoever might stop the ball first.
            if (state.IsKickoffTurn)
            {
                foreach (Cell cell in path)
                {
                    Team? goal = Board.GoalOwner(cell);
                    if (goal.HasValue && goal.Value != kicker.Team)
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Kicks the ball and records the kicker, resolving the path in the order of RULES.md 6.3:
        /// save, goal cell, landing cell, then interceptions on the way. A piece where the ball
        /// ends takes it, and an empty cell leaves it loose. A goal adds to the score and leaves
        /// the ball where it was: <see cref="Match"/> then ends the turn and resets for the kickoff.
        /// </summary>
        /// <exception cref="InvalidOperationException">The kick is illegal. The state is unchanged.</exception>
        internal KickResult Apply(MatchState state)
        {
            if (!CanApply(state))
                throw new InvalidOperationException(
                    $"A kick of direction {Direction} and power {Power} is not allowed here.");

            Piece kicker = state.BallCarrier;
            IReadOnlyList<Cell> path = PathOf(kicker);
            Team opponents = kicker.Team == Team.Home ? Team.Away : Team.Home;
            Piece keeper = state.GetPiece(opponents, 0);
            int saveAt = SaveIndex(path, keeper, opponents);

            var entered = new List<Cell>();
            var contests = new List<ContestResult>();
            Piece holder = null;
            bool reachedGoal = false;
            Team? goalFor = null;

            for (int i = 0; i < path.Count; i++)
            {
                Cell cell = path[i];
                entered.Add(cell);

                // Step 1: the keeper's one save attempt.
                if (i == saveAt)
                {
                    ContestResult save = Contests.Roll(state, ContestKind.Save, cell, keeper, kicker);
                    contests.Add(save);
                    if (save.TakerWon)
                    {
                        // The keeper takes the ball into its own cell.
                        if (cell != keeper.Cell)
                            entered.Add(keeper.Cell);
                        holder = keeper;
                        break;
                    }
                }

                Piece occupant = state.PieceAt(cell);

                // Step 2: a goal cell stops the ball. The kicker's own keeper on it takes the
                // ball. Otherwise it is a goal for the team attacking that end, whoever
                // stands there.
                if (Board.IsGoalCell(cell))
                {
                    reachedGoal = true;
                    if (occupant != null && occupant.Team == kicker.Team)
                        holder = occupant;
                    else
                        goalFor = Board.GoalOwner(cell) == Team.Home ? Team.Away : Team.Home;
                    break;
                }

                if (occupant == null)
                    continue;

                // Step 3: the landing cell hands over the ball with no contest.
                if (i == path.Count - 1)
                {
                    holder = occupant;
                    break;
                }

                // Step 4: an opposing piece on the way contests. Teammates are passed through,
                // and so is a keeper in its own zone, whose chance was the save.
                bool zoneKeeper = occupant.IsGoalkeeper && Board.IsInGoalZone(occupant.Team, cell);
                if (occupant.Team != kicker.Team && !zoneKeeper)
                {
                    ContestResult interception =
                        Contests.Roll(state, ContestKind.Interception, cell, occupant, kicker);
                    contests.Add(interception);
                    if (interception.TakerWon)
                    {
                        holder = occupant;
                        break;
                    }
                }
            }

            state.SetKicker(kicker);
            if (goalFor.HasValue)
            {
                // The ball is dead. The score changes now and Match ends the turn (RULES.md 9.3).
                state.AddGoal(goalFor.Value);
            }
            else if (holder != null)
                state.GiveBall(holder);
            else
                state.SetLooseBall(entered[entered.Count - 1]);

            return new KickResult(
                kicker.Cell, entered.AsReadOnly(), contests.AsReadOnly(), holder, reachedGoal, goalFor);
        }

        // The path index of the keeper's save (RULES.md 6.3 step 1), or -1 for none: the first
        // cell inside the zone that is the keeper's own or next to it, if the keeper stands in
        // the zone. Landing on a keeper outside a goal cell hands it the ball (step 3) instead.
        private static int SaveIndex(IReadOnlyList<Cell> path, Piece keeper, Team opponents)
        {
            if (!Board.IsInGoalZone(opponents, keeper.Cell))
                return -1;

            for (int i = 0; i < path.Count; i++)
            {
                if (!Board.IsInGoalZone(opponents, path[i]))
                    continue;
                if (path[i] != keeper.Cell && !path[i].IsAdjacentTo(keeper.Cell))
                    continue;

                bool landsOnKeeperOutsideGoal =
                    i == path.Count - 1 && path[i] == keeper.Cell && !Board.IsGoalCell(path[i]);
                return landsOnKeeperOutsideGoal ? -1 : i;
            }

            return -1;
        }

        private IReadOnlyList<Cell> PathOf(Piece kicker) =>
            KickPath.Cells(kicker.Cell, Direction, KickPower.DistanceCells(Power, kicker.Stats.ShotPower));
    }
}
