using System;
using KickOff.Core;

namespace KickOff.Input
{
    /// <summary>Why a press did nothing. <see cref="None"/> means it did something, or nothing was wanted.</summary>
    public enum PressRejection
    {
        None,
        NotYourPiece,
        AlreadyMoved,
        Occupied,
        OutOfReach,
        GoalCell,
        KeeperZone,
        KickOffPitch,
        KickoffGoal
    }

    /// <summary>
    /// Works out why a press or a kick was refused, and the one-line reason to show. Pure reading
    /// of the match: it changes nothing and never decides legality, which stays in Core. It
    /// follows <see cref="PieceSelection.Press"/> case by case. Plain C#, no UnityEngine.
    /// </summary>
    public static class PressFeedback
    {
        /// <summary>
        /// The reason the press on <paramref name="cell"/> will do nothing, called before the
        /// press is applied. A press that selects, moves or deselects without anything wrong
        /// gives <see cref="PressRejection.None"/>.
        /// </summary>
        /// <param name="selected">The piece selected before the press, or null.</param>
        public static PressRejection Evaluate(MatchState state, Piece selected, bool aiming, Cell? cell)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (aiming || !cell.HasValue || state.IsMatchOver)
                return PressRejection.None;

            Cell target = cell.Value;
            if (selected != null && new MoveCommand(selected.Team, selected.Slot, target).CanApply(state))
                return PressRejection.None;

            Piece pressed = state.PieceAt(target);
            if (pressed == selected && pressed != null)
                return PressRejection.None;

            if (pressed != null)
            {
                if (Movement.CanMove(state, pressed) || Aiming.CanAim(state, pressed))
                    return PressRejection.None;

                // Something is selected and its destination is taken by a piece that cannot be picked up.
                if (selected != null && pressed.Team != state.TeamToPlay)
                    return PressRejection.Occupied;

                return pressed.Team != state.TeamToPlay ? PressRejection.NotYourPiece : PressRejection.AlreadyMoved;
            }

            // An empty cell. With nothing selected it is just a press on the grass.
            if (selected == null)
                return PressRejection.None;
            if (!Movement.CanMove(state, selected))
                return PressRejection.AlreadyMoved;

            if (Math.Abs(target.Column - selected.Cell.Column) > selected.Stats.MaxSideMovement
                || Math.Abs(target.Row - selected.Cell.Row) > selected.Stats.MaxForwardMovement)
                return PressRejection.OutOfReach;
            if (selected.IsGoalkeeper)
                return PressRejection.KeeperZone;
            return Board.IsGoalCell(target) ? PressRejection.GoalCell : PressRejection.OutOfReach;
        }

        /// <summary>
        /// Why a kick that <see cref="KickCommand.CanApply"/> refuses is illegal (RULES.md 6.2 and 8.3):
        /// <see cref="PressRejection.KickOffPitch"/> or <see cref="PressRejection.KickoffGoal"/>.
        /// <see cref="PressRejection.None"/> if the kick is allowed.
        /// </summary>
        public static PressRejection EvaluateKick(MatchState state, KickCommand kick)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (kick.CanApply(state))
                return PressRejection.None;

            Piece kicker = state.BallCarrier;
            if (kicker == null)
                return PressRejection.None;

            // The shortest kick going that way: if its first cell is off the pitch, every power is.
            if (KickPath.Cells(kicker.Cell, kick.Direction, 1).Count == 0)
                return PressRejection.KickOffPitch;
            return state.IsKickoffTurn ? PressRejection.KickoffGoal : PressRejection.None;
        }

        /// <summary>A short reason that fits a 360 px screen, or empty for <see cref="PressRejection.None"/>.</summary>
        public static string Text(PressRejection rejection)
        {
            switch (rejection)
            {
                case PressRejection.NotYourPiece: return "Not your piece";
                case PressRejection.AlreadyMoved: return "That piece is done moving";
                case PressRejection.Occupied: return "That cell is taken";
                case PressRejection.OutOfReach: return "Too far for that piece";
                case PressRejection.GoalCell: return "Only keepers use goal cells";
                case PressRejection.KeeperZone: return "Keeper stays in its end rows";
                case PressRejection.KickOffPitch: return "That kick leaves the pitch";
                case PressRejection.KickoffGoal: return "No goal on a kickoff turn";
                default: return string.Empty;
            }
        }
    }
}
