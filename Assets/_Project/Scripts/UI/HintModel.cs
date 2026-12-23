namespace KickOff.UI
{
    /// <summary>The first-turn hints, in the order a player meets them.</summary>
    public enum HintId
    {
        Select,
        Move,
        CarrierMove,
        Aim,
        Finish
    }

    /// <summary>What the player has done so far this turn, for <see cref="HintModel.Observe"/>.</summary>
    public struct HintObservation
    {
        public int TurnNumber;

        /// <summary>A piece is selected (and not yet aiming).</summary>
        public bool Selected;

        /// <summary>The selected piece holds the ball.</summary>
        public bool SelectedHasBall;

        /// <summary>The aim marker is up.</summary>
        public bool Aiming;

        /// <summary>The team to play has moved a piece this turn.</summary>
        public bool Moved;

        /// <summary>The team to play has kicked this turn.</summary>
        public bool Kicked;
    }

    /// <summary>
    /// Short hints for the very first turn of a session: select a piece, tap a dotted cell, aim and
    /// kick if it holds the ball, then Finish Turn. Each is shown once as the player gets to it and
    /// can be dismissed; none ever blocks input. When the first turn has been finished they never
    /// come back, even in a later match. Plain C#, in memory only (settings persistence is KO-054).
    /// <see cref="HudModel"/> decides whether a goal, turnover, notice or Start turn prompt wins
    /// the message line: this class only says what the hint would be.
    /// </summary>
    public sealed class HintModel
    {
        private const int FirstTurn = 1;

        private int _usedMask;

        /// <summary>"Hints on/off". On by default. Turning it off hides the current hint and uses none up.</summary>
        public bool HintsEnabled { get; set; } = true;

        /// <summary>True once the first turn has been finished. No hint shows again this session.</summary>
        public bool Completed { get; private set; }

        /// <summary>The hint to show now, or null.</summary>
        public HintId? Current { get; private set; }

        /// <summary>The words for <see cref="Current"/>, or null.</summary>
        public string Text => HintsEnabled && Current.HasValue ? TextFor(Current.Value) : null;

        /// <summary>Works out which hint fits what the player has done. Call after every press.</summary>
        public void Observe(HintObservation seen)
        {
            if (seen.TurnNumber != FirstTurn)
                Completed = true;

            if (Completed || !HintsEnabled)
            {
                // A hidden hint is not used up: it is picked again when hints come back on.
                Current = null;
                return;
            }

            HintId wanted = Wanted(seen);
            if (Current == wanted)
                return;

            if (Current.HasValue)
                Use(Current.Value);
            Current = IsUsed(wanted) ? (HintId?)null : wanted;
        }

        /// <summary>The player dismissed the hint on show. It is gone for good and the next one waits its turn.</summary>
        public void Dismiss()
        {
            if (!Current.HasValue)
                return;

            Use(Current.Value);
            Current = null;
        }

        public static string TextFor(HintId hint)
        {
            switch (hint)
            {
                case HintId.Select: return "Your turn: tap one of your pieces to select it.";
                case HintId.Move: return "Now tap a dotted cell to move it there. Moves are final.";
                case HintId.CarrierMove:
                    return "This piece has the ball. Tap a dotted cell to move it, or tap it again to aim a kick.";
                case HintId.Aim:
                    return "Press to lock the arrow, hold to charge the bar, let go to kick. A quick tap is a short pass.";
                default: return "Done with your moves? Press Finish Turn.";
            }
        }

        private static HintId Wanted(HintObservation seen)
        {
            if (seen.Aiming && !seen.Kicked)
                return HintId.Aim;
            if (seen.Moved || seen.Kicked)
                return HintId.Finish;
            if (seen.Selected)
                return seen.SelectedHasBall ? HintId.CarrierMove : HintId.Move;
            return HintId.Select;
        }

        private bool IsUsed(HintId hint) => (_usedMask & (1 << (int)hint)) != 0;

        private void Use(HintId hint) => _usedMask |= 1 << (int)hint;
    }
}
