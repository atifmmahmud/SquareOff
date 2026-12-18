using System;
using KickOff.Core;
using KickOff.Input;
using KickOff.View;

namespace KickOff.App
{
    /// <summary>
    /// Turns a press on the pitch into a selection, a move or an aim, then redraws the board.
    /// The rules are all in Core: this only passes things along to the <see cref="Match"/>.
    /// </summary>
    public sealed class MatchController
    {
        private readonly Match _match;
        private readonly BoardView _view;
        private readonly PieceSelection _selection = new PieceSelection();

        // Null unless aiming.
        private AimSpin _aim;

        // Null unless the press that locked the aim is held, or has made the kick.
        private PowerCharge _charge;

        public MatchController(Match match, BoardView view)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _view.Show(_match.State);
        }

        /// <summary>Where the aim marker points, or null if not aiming.</summary>
        public byte? AimDirection => _aim?.Direction;

        /// <summary>The kick the last release made, until the next press. Nothing applies it yet.</summary>
        public KickCommand? ReadyKick { get; private set; }

        /// <summary>While aiming, a press anywhere locks the direction and starts charging.</summary>
        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public void Press(Cell? cell)
        {
            if (_aim != null)
            {
                if (ReadyKick.HasValue)
                {
                    // Until KO-018 flies the ball, the next press aims again.
                    ReadyKick = null;
                    _charge = null;
                    _aim.Unlock();
                    ShowPower();
                }
                else if (_charge == null)
                {
                    _aim.Lock();
                    _charge = new PowerCharge(_selection.Selected.Stats.ShotPower);
                }

                return;
            }

            MoveCommand? move = _selection.Press(_match.State, cell);
            if (move.HasValue)
            {
                _match.Move(move.Value);
                _view.Show(_match.State);
            }

            if (_selection.IsAiming)
                _aim = new AimSpin(_selection.Selected.Stats.KickAccuracy);

            ShowSelection();
            ShowAim();
        }

        /// <summary>
        /// The player lifted the press. It kicks only if this press locked the aim, so the
        /// release of the tap that starts aiming does nothing.
        /// </summary>
        public void Release()
        {
            if (_charge == null || ReadyKick.HasValue)
                return;

            // KO-018: apply this through the Match, or if it is illegal (RULES.md 6.2 and 8.3)
            // drop it and unlock the marker.
            ReadyKick = new KickCommand(_aim.Direction, _charge.Power);
            ShowPower();
        }

        /// <summary>
        /// The press was taken away (focus lost, touch cancelled), which is not a release.
        /// The charge is dropped. The direction stays locked, because a kick cannot be
        /// cancelled (RULES.md 5.2): the next press charges again.
        /// </summary>
        public void CancelPress()
        {
            if (ReadyKick.HasValue)
                return;

            _charge = null;
            ShowPower();
        }

        /// <summary>Turns the aim marker or fills the power bar. Call once a frame.</summary>
        public void Tick(float seconds)
        {
            if (_aim == null || ReadyKick.HasValue)
                return;

            long microseconds = (long)Math.Round(seconds * 1000000.0);
            _aim.Advance(microseconds);
            _charge?.Advance(microseconds);
            ShowAim();
            ShowPower();
        }

        /// <summary>Ends the turn and passes play. Does nothing once the match is over.</summary>
        public void FinishTurn()
        {
            if (_match.State.IsMatchOver)
                return;

            _selection.Clear();
            _aim = null;
            // A kick still being charged is dropped (RULES.md 3.1).
            _charge = null;
            ReadyKick = null;
            _match.FinishTurn();
            _view.Show(_match.State);
            ShowSelection();
            ShowAim();
            ShowPower();
        }

        private void ShowSelection() =>
            _view.ShowSelection(_selection.Selected?.Cell, _selection.Destinations);

        private void ShowAim() =>
            _view.ShowAim(_aim == null ? (Cell?)null : _selection.Selected.Cell, _aim?.Direction ?? 0);

        // Hidden during the tap window. After a release it stays, so a tap shows the 2 cells.
        private void ShowPower()
        {
            bool shown = _charge != null && (_charge.IsCharging || ReadyKick.HasValue);
            _view.ShowPower(
                shown ? _selection.Selected.Cell : (Cell?)null,
                _aim?.Direction ?? 0,
                shown ? _charge.BarMicroCells / (float)KickPower.MicroCellsPerCell : 0f,
                shown ? _charge.CeilingCells : 0);
        }
    }
}
