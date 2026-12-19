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
        /// Kicks the ball and records the kicker. A piece where the ball ends takes it, and an
        /// empty cell leaves it loose (RULES.md 6.3).
        /// </summary>
        /// <exception cref="InvalidOperationException">The kick is illegal. The state is unchanged.</exception>
        internal KickResult Apply(MatchState state)
        {
            if (!CanApply(state))
                throw new InvalidOperationException(
                    $"A kick of direction {Direction} and power {Power} is not allowed here.");

            Piece kicker = state.BallCarrier;
            var entered = new List<Cell>();
            foreach (Cell cell in PathOf(kicker))
            {
                entered.Add(cell);

                // KO-019: the save of RULES.md 6.3 step 1 is contested here. Until then no
                // keeper saves.

                // A goal cell ends the kick. A keeper standing on it takes the ball below.
                // KO-020: any keeper but the kicker's own concedes a goal instead, as does
                // an empty goal cell. Until then the ball is held or lies there.
                if (Board.IsGoalCell(cell))
                    break;

                // KO-019: an opposing piece on a pass-through cell (step 4) contests here.
                // Until then the ball passes everyone on the way.
            }

            Cell end = entered[entered.Count - 1];
            var result = new KickResult(kicker.Cell, entered.AsReadOnly());

            state.SetKicker(kicker);
            Piece receiver = state.PieceAt(end);
            if (receiver != null)
                state.GiveBall(receiver);
            else
                state.SetLooseBall(end);

            return result;
        }

        private IReadOnlyList<Cell> PathOf(Piece kicker) =>
            KickPath.Cells(kicker.Cell, Direction, KickPower.DistanceCells(Power, kicker.Stats.ShotPower));
    }
}
