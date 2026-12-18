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

        public MatchController(Match match, BoardView view)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _view.Show(_match.State);
        }

        /// <summary>Where the aim marker points, or null if not aiming.</summary>
        public byte? AimDirection => _aim?.Direction;

        /// <summary>While aiming, a press anywhere locks the direction.</summary>
        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public void Press(Cell? cell)
        {
            if (_aim != null)
            {
                _aim.Lock();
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

        /// <summary>The press ended. A locked marker starts turning again.</summary>
        // KO-017: a release here makes the kick from _aim.Direction and the time held.
        public void Release() => _aim?.Unlock();

        /// <summary>Turns the aim marker. Call once a frame.</summary>
        public void Tick(float seconds)
        {
            if (_aim == null)
                return;

            _aim.Advance((long)Math.Round(seconds * 1000000.0));
            ShowAim();
        }

        /// <summary>Ends the turn and passes play. Does nothing once the match is over.</summary>
        public void FinishTurn()
        {
            if (_match.State.IsMatchOver)
                return;

            _selection.Clear();
            _aim = null;
            _match.FinishTurn();
            _view.Show(_match.State);
            ShowSelection();
            ShowAim();
        }

        private void ShowSelection() =>
            _view.ShowSelection(_selection.Selected?.Cell, _selection.Destinations);

        private void ShowAim() =>
            _view.ShowAim(_aim == null ? (Cell?)null : _selection.Selected.Cell, _aim?.Direction ?? 0);
    }
}
