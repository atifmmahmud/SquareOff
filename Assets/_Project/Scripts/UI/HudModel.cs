using System;
using KickOff.Core;

namespace KickOff.UI
{
    /// <summary>
    /// What the HUD says and which buttons work. Plain C# so it is tested without a scene:
    /// <see cref="HudView"/> only draws it. It never changes the match; Finish Turn is
    /// passed on through <see cref="FinishConfirmed"/>.
    /// </summary>
    public sealed class HudModel
    {
        public const string FinishLabel = "Finish Turn";
        public const string ConfirmLabel = "Finish";
        public const string CancelLabel = "Keep playing";
        public const string StartLabel = "Start turn";
        public const string BackToMenuLabel = "Back to menu";
        public const string HelpLabel = "Help";
        public const string HintDismissLabel = "Got it";
        public const string PassReminder = "Pass: tap the ball carrier twice, then press and release quickly.";

        private int _turn;
        private bool _kickAvailable;

        /// <summary>
        /// Ask before Finish Turn (RULES.md 3.1: a turn is final). A setting in KO-054, on by default.
        /// </summary>
        public bool ConfirmBeforeFinish { get; set; } = true;

        public int HomeScore { get; private set; }

        public int AwayScore { get; private set; }

        public Team TeamToPlay { get; private set; }

        public bool IsMatchOver { get; private set; }

        /// <summary>"Half 1, turn 3 of 10", or "Full time" once the match is over (RULES.md 9.1).</summary>
        public string TurnText { get; private set; } = string.Empty;

        /// <summary>"Home to play", "Away to kick off", or empty when the match is over.</summary>
        public string WhoseTurnText { get; private set; } = string.Empty;

        /// <summary>Why the ball or the turn changed, or empty.</summary>
        public string MessageText { get; private set; } = string.Empty;

        /// <summary>"Full time: Home win, 3–1", or empty while the match is on.</summary>
        public string ResultText { get; private set; } = string.Empty;

        /// <summary>False after a goal until the first action of the next turn, and once the match is over.</summary>
        public bool FinishEnabled { get; private set; }

        /// <summary>True while the inline "Finish this turn?" question is showing.</summary>
        public bool IsConfirming { get; private set; }

        public string ConfirmPrompt => $"Finish {TeamName(TeamToPlay)}'s turn? Moves are final.";

        /// <summary>True after a goal until Start turn is pressed (RULES.md 9.3). Shown in place of Finish Turn.</summary>
        public bool StartVisible { get; private set; }

        /// <summary>"Away: start the kickoff turn", or empty when Start turn is not showing.</summary>
        public string StartPrompt => StartVisible ? $"{TeamName(TeamToPlay)}: start the kickoff turn" : string.Empty;

        /// <summary>True at full time. Shown in place of Finish Turn.</summary>
        public bool BackToMenuVisible => IsMatchOver;

        /// <summary>True while <see cref="MessageText"/> is a first-turn hint, which can be dismissed.</summary>
        public bool HintVisible { get; private set; }

        /// <summary>
        /// True while the team to play can still kick, so the pass reminder shows. A separate line under
        /// the message, so it never hides a goal, notice, turnover or hint. Hidden while the Finish
        /// question is up.
        /// </summary>
        public bool ReminderVisible => _kickAvailable && !IsMatchOver && !StartVisible && !IsConfirming;

        public string ReminderText => ReminderVisible ? PassReminder : string.Empty;

        /// <summary>The Help button is always there. It opens the guide and changes no match state.</summary>
        public bool HelpVisible => true;

        /// <summary>Raised when Help is pressed. The app opens the guide; nothing in the match changes.</summary>
        public event Action HelpRequested;

        /// <summary>Raised when the hint is dismissed, so its owner can use it up and refresh.</summary>
        public event Action HintDismissed;

        /// <summary>Raised when Back to menu is pressed. It changes no match state.</summary>
        public event Action BackToMenuRequested;

        public event Action FinishConfirmed;

        /// <summary>Raised when Start turn is pressed. It changes no match state.</summary>
        public event Action StartRequested;

        /// <summary>Raised when anything the HUD shows changed.</summary>
        public event Action Changed;

        /// <param name="goalScorer">The team credited with the goal that ended the last turn, if no action has followed.</param>
        /// <param name="lastTurnover">The surrounded-carrier turnover that ended the last turn, if any.</param>
        /// <param name="canFinishTurn">Whether the controller will accept Finish Turn.</param>
        /// <param name="awaitingStart">Whether the controller is waiting for Start turn after a goal.</param>
        /// <param name="notice">A short, passing reason for a refused press. Wins over the turnover message, loses to a goal.</param>
        /// <param name="hint">A first-turn hint. Shown only when nothing else is on the message line.</param>
        /// <param name="kickAvailable">Whether the team to play can still start a kick (not aiming, not kicked, not waiting).</param>
        public void Refresh(
            MatchState state, Team? goalScorer, Turnover? lastTurnover, bool canFinishTurn, bool awaitingStart = false,
            string notice = null, string hint = null, bool kickAvailable = false)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            HomeScore = state.HomeScore;
            AwayScore = state.AwayScore;
            TeamToPlay = state.TeamToPlay;
            IsMatchOver = state.IsMatchOver;
            TurnText = TurnLabel(state);
            WhoseTurnText = state.IsMatchOver
                ? string.Empty
                : $"{TeamName(state.TeamToPlay)} to {(state.IsKickoffTurn ? "kick off" : "play")}";
            ResultText = ResultLabel(state);
            // Priority: goal, then a fresh refusal notice, then the surrounded turnover (which the
            // match keeps for the whole turn, so it must not hide a newer notice), then a hint.
            string goal = GoalMessage(state, goalScorer);
            MessageText = goal;
            if (MessageText.Length == 0 && !state.IsMatchOver && !string.IsNullOrEmpty(notice))
                MessageText = notice;
            if (MessageText.Length == 0)
                MessageText = TurnoverMessage(state, lastTurnover);
            StartVisible = awaitingStart && !state.IsMatchOver;
            FinishEnabled = canFinishTurn && !state.IsMatchOver && !StartVisible;

            // A new turn, or a turn that cannot be finished, drops a question left open.
            if (state.TurnNumber != _turn || !FinishEnabled)
                IsConfirming = false;
            _turn = state.TurnNumber;

            // A hint only fills an empty line: never over a goal, turnover, notice or Start turn,
            // and never while the Finish question is up.
            HintVisible = false;
            if (MessageText.Length == 0 && !string.IsNullOrEmpty(hint) && !state.IsMatchOver
                && !StartVisible && !IsConfirming)
            {
                MessageText = hint;
                HintVisible = true;
            }

            _kickAvailable = kickAvailable;

            Changed?.Invoke();
        }

        /// <summary>The Help button. Changes nothing but what is on screen.</summary>
        public void PressHelp() => HelpRequested?.Invoke();

        /// <summary>The "Got it" button. Does nothing unless a hint is showing.</summary>
        public void DismissHint()
        {
            if (HintVisible)
                HintDismissed?.Invoke();
        }

        /// <summary>The Back to menu button. Does nothing unless the match is over.</summary>
        public void PressBackToMenu()
        {
            if (BackToMenuVisible)
                BackToMenuRequested?.Invoke();
        }

        /// <summary>The Start turn button. Does nothing unless it is showing.</summary>
        public void PressStart()
        {
            if (StartVisible)
                StartRequested?.Invoke();
        }

        /// <summary>The Finish Turn button. Asks first when <see cref="ConfirmBeforeFinish"/> is on.</summary>
        public void PressFinish()
        {
            if (!FinishEnabled)
                return;

            if (ConfirmBeforeFinish)
            {
                IsConfirming = true;
                Changed?.Invoke();
            }
            else
            {
                FinishConfirmed?.Invoke();
            }
        }

        /// <summary>The "Finish" answer. Does nothing unless the question is showing.</summary>
        public void Confirm()
        {
            if (!IsConfirming)
                return;

            IsConfirming = false;
            if (FinishEnabled)
                FinishConfirmed?.Invoke();
            else
                Changed?.Invoke();
        }

        /// <summary>The "Keep playing" answer, or a press on the pitch. Play goes on.</summary>
        public void Cancel()
        {
            if (!IsConfirming)
                return;

            IsConfirming = false;
            Changed?.Invoke();
        }

        public static string TeamName(Team team) => team == Team.Home ? "Home" : "Away";

        /// <summary>Round shape for Home, rounded square for Away (docs/art/STYLE.md).</summary>
        public static string ShapeName(Team team) => team == Team.Home ? "circle" : "square";

        public static string TurnLabel(MatchState state)
        {
            if (state.IsMatchOver)
                return "Full time";
            return $"Half {state.Half}, turn {state.TurnInHalf} of {MatchState.TurnsPerHalf / 2}";
        }

        public static string ResultLabel(MatchState state)
        {
            MatchResult? result = state.Result;
            if (!result.HasValue)
                return string.Empty;

            string score = $"{state.HomeScore}\u2013{state.AwayScore}";
            switch (result.Value)
            {
                case MatchResult.HomeWin: return $"Full time: Home win, {score}";
                case MatchResult.AwayWin: return $"Full time: Away win, {score}";
                default: return $"Full time: Draw, {score}";
            }
        }

        private static string GoalMessage(MatchState state, Team? goalScorer)
        {
            if (!goalScorer.HasValue)
                return string.Empty;

            string goal = $"Goal for {TeamName(goalScorer.Value)}!";
            if (state.IsMatchOver)
                return goal;
            return $"{goal} {TeamName(state.TeamToPlay)} kicks off.";
        }

        private static string TurnoverMessage(MatchState state, Turnover? turnover)
        {
            if (!turnover.HasValue || state.IsMatchOver)
                return string.Empty;

            Turnover t = turnover.Value;
            return $"{TeamName(t.From)}'s carrier was surrounded: {TeamName(t.To)} took the ball at {t.ToCell}.";
        }
    }
}
