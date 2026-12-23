using System;
using System.Collections.Generic;
using KickOff.Core;
using KickOff.Input;
using KickOff.View;

namespace KickOff.App
{
    /// <summary>
    /// Turns a press on the pitch into a selection, a move, an aim or a kick, then redraws the board.
    /// The rules are all in Core: this only passes things along to the <see cref="Match"/>.
    /// </summary>
    public sealed class MatchController
    {
        private readonly Match _match;
        private readonly BoardView _view;
        private readonly PieceSelection _selection = new PieceSelection();

        // Null unless aiming.
        private AimSpin _aim;

        // The team credited with the last goal, until Start turn. Only for the HUD message.
        private Team? _goalScorer;

        // Set by a goal. The next (kickoff) turn is already in place but waits for Start turn
        // (RULES.md 9.3). Not match state: it is never sent over the network.
        private bool _awaitingStart;

        // Null unless the press that locked the aim is held.
        private PowerCharge _charge;

        // The cue for the last refused press. Cosmetic: it gates nothing and the next action clears it.
        private readonly PressCue _cue = new PressCue();

        // Where a desktop pointer is, or null. Touch never sets it.
        private Cell? _hoverCell;

        public MatchController(Match match, BoardView view)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _view.Show(_match.State);
        }

        /// <summary>Raised after a press, a release or Finish Turn has changed anything shown.</summary>
        public event Action Changed;

        /// <summary>
        /// Raised after a move or kick has rolled contests, before <see cref="Changed"/>. The match
        /// has already decided them: this is for a cosmetic popup and gates nothing.
        /// </summary>
        public event Action<IReadOnlyList<ContestResult>> ContestsResolved;

        public MatchState State => _match.State;

        /// <summary>The surrounded carrier turnover that ended the last turn, or null (RULES.md 7.3).</summary>
        public Turnover? LastTurnover => _match.LastTurnover;

        /// <summary>The team credited with the goal that ended the last turn, until Start turn.</summary>
        public Team? GoalScorer => _goalScorer;

        /// <summary>
        /// True after a goal until <see cref="StartTurn"/> (RULES.md 9.3). Never true once the
        /// match is over. While true, presses, selection and Finish Turn are ignored.
        /// </summary>
        public bool AwaitingStart => _awaitingStart && !_match.State.IsMatchOver;

        /// <summary>False when the match is over, and while waiting for Start turn.</summary>
        public bool CanFinishTurn => !_match.State.IsMatchOver && !AwaitingStart;

        /// <summary>
        /// The one-line reason for the last refused press while it is still showing, or null. It is
        /// only for the HUD message and changes nothing.
        /// </summary>
        public string Notice => _cue.TextVisible ? _cue.Text : null;

        /// <summary>The selected piece, or null. For hints only.</summary>
        public Piece SelectedPiece => _selection.Selected;

        /// <summary>True while the aim marker is up (also while charging). For hints only.</summary>
        public bool IsAiming => _aim != null;

        /// <summary>
        /// True while the team to play can still start a kick: it has the ball, has not kicked, and is
        /// not aiming or waiting for Start turn. Only for the pass reminder and the blinking ball.
        /// </summary>
        public bool KickAvailable => KickAvailability.IsAvailable(_match.State, AwaitingStart, IsAiming);

        /// <summary>Where the aim marker points, or null if not aiming.</summary>
        public byte? AimDirection => _aim?.Direction;

        /// <summary>While aiming, a press anywhere locks the direction and starts charging.</summary>
        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public void Press(Cell? cell)
        {
            if (AwaitingStart)
                return;

            if (_aim != null)
            {
                if (_charge == null)
                {
                    _aim.Lock();
                    _charge = new PowerCharge(_selection.Selected.Stats.ShotPower);
                }

                return;
            }

            PressRejection rejection = PressFeedback.Evaluate(_match.State, _selection.Selected, false, cell);
            MoveCommand? move = _selection.Press(_match.State, cell);
            if (rejection != PressRejection.None)
                StartCue(cell.Value, rejection);
            else
                ClearCue();

            if (move.HasValue)
            {
                MoveResult moved = _match.Move(move.Value);
                _view.Transition(_match.State);
                if (moved.Tackle.HasValue)
                    ContestsResolved?.Invoke(new[] { moved.Tackle.Value });
            }

            if (_selection.IsAiming)
                _aim = new AimSpin(_selection.Selected.Stats.KickAccuracy);

            ShowSelection();
            ShowAim();
            ShowHover();
            Changed?.Invoke();
        }

        /// <summary>
        /// The player lifted the press. It kicks only if this press locked the aim, so the
        /// release of the tap that starts aiming does nothing. An illegal kick (RULES.md 6.2
        /// and 8.3) is not made: the marker turns again and the team keeps its kick.
        /// </summary>
        public void Release()
        {
            if (_charge == null)
                return;

            var kick = new KickCommand(_aim.Direction, _charge.Power);
            _charge = null;
            if (kick.CanApply(_match.State))
            {
                KickResult result = _match.Kick(kick);
                _goalScorer = result.GoalFor;
                _awaitingStart = result.GoalFor.HasValue;
                _selection.Clear();
                _aim = null;
                _view.Transition(_match.State, result.Path);
                ClearCue();
                ShowSelection();
                if (result.Contests.Count > 0)
                    ContestsResolved?.Invoke(result.Contests);
            }
            else
            {
                _aim.Unlock();
                // The marker already shows the kick as illegal: this says why.
                PressRejection rejection = PressFeedback.EvaluateKick(_match.State, kick);
                if (rejection != PressRejection.None)
                    StartCue(_selection.Selected.Cell, rejection);
            }

            ShowAim();
            ShowPower();
            ShowHover();
            Changed?.Invoke();
        }

        /// <summary>
        /// The press was taken away (focus lost, touch cancelled), which is not a release.
        /// The charge is dropped. The direction stays locked, because a kick cannot be
        /// cancelled (RULES.md 5.2): the next press charges again.
        /// </summary>
        public void CancelPress()
        {
            _charge = null;
            ShowAim();
            ShowPower();
        }

        /// <summary>Turns the aim marker or fills the power bar. Call once a frame.</summary>
        public void Tick(float seconds)
        {
            if (_aim == null)
                return;

            long microseconds = (long)Math.Round(seconds * 1000000.0);
            _aim.Advance(microseconds);
            _charge?.Advance(microseconds);
            ShowAim();
            ShowPower();
        }

        /// <summary>
        /// Moves the refused-press cue on. Call once a frame with unscaled time: it is cosmetic.
        /// Raises <see cref="Changed"/> when the reason stops showing, so the HUD drops it.
        /// </summary>
        public void TickCue(float seconds)
        {
            if (!_cue.Active)
                return;

            bool textEnded = _cue.Tick(seconds);
            ShowCue();
            if (textEnded)
                Changed?.Invoke();
        }

        /// <summary>
        /// The desktop pointer is over a cell, or null when it is off the pitch, over the HUD or gone.
        /// Touch never calls this. It draws a hover and changes nothing else.
        /// </summary>
        public void Hover(Cell? cell)
        {
            _hoverCell = cell;
            ShowHover();
        }

        /// <summary>
        /// The kicking-off team's Start turn button (RULES.md 9.3). Lets the turn after a goal
        /// begin. Changes no match state. Does nothing unless <see cref="AwaitingStart"/>.
        /// </summary>
        public void StartTurn()
        {
            if (!AwaitingStart)
                return;

            _awaitingStart = false;
            _goalScorer = null;
            ShowHover();
            Changed?.Invoke();
        }

        /// <summary>
        /// Ends the turn and passes play. Does nothing once the match is over, or while
        /// <see cref="CanFinishTurn"/> is false after a goal.
        /// </summary>
        public void FinishTurn()
        {
            if (!CanFinishTurn)
                return;

            _selection.Clear();
            _aim = null;
            // A kick still being charged is dropped (RULES.md 3.1).
            _charge = null;
            _match.FinishTurn();
            _view.Transition(_match.State);
            ClearCue();
            ShowSelection();
            ShowAim();
            ShowPower();
            ShowHover();
            Changed?.Invoke();
        }

        private void StartCue(Cell cell, PressRejection rejection)
        {
            Piece there = _match.State.PieceAt(cell);
            _cue.Start(cell, PressFeedback.Text(rejection), there != null, _view.ReducedMotion);
            ShowCue();
        }

        private void ClearCue()
        {
            _cue.Clear();
            ShowCue();
        }

        private void ShowCue()
        {
            if (!_cue.CellVisible)
            {
                _view.ShowCue(null, -1, 0f, 0f);
                return;
            }

            Piece there = _match.State.PieceAt(_cue.Cell);
            _view.ShowCue(_cue.Cell, _cue.HasPiece ? BoardView.IndexOf(there) : -1, _cue.ShakeOffset, _cue.Alpha);
        }

        private void ShowHover()
        {
            // Aiming and the wait for Start turn take presses, so nothing is under the pointer to pick.
            HoverInfo hover = HoverResolver.Resolve(
                _match.State, _selection.Selected, _selection.Destinations, _aim != null || AwaitingStart, _hoverCell);
            _view.ShowHover(hover.Cell, hover.Kind);
        }

        private void ShowSelection() =>
            _view.ShowSelection(_selection.Selected?.Cell, _selection.Destinations);

        // Marked illegal if releasing now would not kick. While the marker turns there is no
        // power yet, so the shortest kick (power 1, one cell) is tried: if that is illegal,
        // every power is.
        private void ShowAim()
        {
            if (_aim == null)
            {
                _view.ShowAim(null, 0);
                return;
            }

            var kick = new KickCommand(_aim.Direction, _charge?.Power ?? 1);
            _view.ShowAim(_selection.Selected.Cell, _aim.Direction, !kick.CanApply(_match.State));
        }

        // Hidden during the tap window.
        private void ShowPower()
        {
            bool shown = _charge != null && _charge.IsCharging;
            _view.ShowPower(
                shown ? _selection.Selected.Cell : (Cell?)null,
                _aim?.Direction ?? 0,
                shown
                    ? new PowerBarModel(_selection.Selected.Stats.ShotPower, _charge.Power, _charge.BarMicroCells)
                    : null);
        }
    }
}
