using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>What an applied <see cref="KickCommand"/> did, for the view to show.</summary>
    public readonly struct KickResult
    {
        internal KickResult(
            Cell from, IReadOnlyList<Cell> path, IReadOnlyList<ContestResult> contests,
            Piece holder, bool reachedGoalCell, Team? goalFor)
        {
            From = from;
            Path = path;
            Contests = contests;
            Holder = holder;
            ReachedGoalCell = reachedGoalCell;
            GoalFor = goalFor;
        }

        /// <summary>The kicker's cell.</summary>
        public Cell From { get; }

        /// <summary>
        /// The cells the ball entered, in order, cut short where the kick ended early. Never empty.
        /// A save by a keeper on a neighbouring cell ends the path on the keeper's own cell.
        /// </summary>
        public IReadOnlyList<Cell> Path { get; }

        /// <summary>The save and interception contests rolled, in order. Empty if none.</summary>
        public IReadOnlyList<ContestResult> Contests { get; }

        /// <summary>
        /// The piece holding the ball after the kick, or null if it lies loose on <see cref="To"/>
        /// or the kick was a goal.
        /// </summary>
        public Piece Holder { get; }

        public bool IsLoose => Holder == null && !IsGoal;

        /// <summary>True if the kick scored (RULES.md 9.3). The turn is over and play restarts at a kickoff.</summary>
        public bool IsGoal => GoalFor.HasValue;

        /// <summary>True if the ball entered a goal cell, whoever then held it (RULES.md 6.3 step 2).</summary>
        public bool ReachedGoalCell { get; }

        /// <summary>
        /// The team a goal counts for, or null if no goal. Own goals count for the opponent.
        /// </summary>
        public Team? GoalFor { get; }

        /// <summary>Where the ball ended, carried or loose.</summary>
        public Cell To => Path[Path.Count - 1];
    }
}
