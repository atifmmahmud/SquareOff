using System;
using KickOff.Core;
using KickOff.Input;
using KickOff.View;

namespace KickOff.App
{
    /// <summary>
    /// Turns a press on the pitch into a selection or a move, then redraws the board.
    /// The rules are all in Core: this only passes things along to the <see cref="Match"/>.
    /// </summary>
    public sealed class MatchController
    {
        private readonly Match _match;
        private readonly BoardView _view;
        private readonly PieceSelection _selection = new PieceSelection();

        public MatchController(Match match, BoardView view)
        {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _view.Show(_match.State);
        }

        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public void Press(Cell? cell)
        {
            MoveCommand? move = _selection.Press(_match.State, cell);
            if (move.HasValue)
            {
                _match.Move(move.Value);
                _view.Show(_match.State);
            }

            ShowSelection();
        }

        /// <summary>Ends the turn and passes play. Does nothing once the match is over.</summary>
        public void FinishTurn()
        {
            if (_match.State.IsMatchOver)
                return;

            _selection.Clear();
            _match.FinishTurn();
            _view.Show(_match.State);
            ShowSelection();
        }

        private void ShowSelection() =>
            _view.ShowSelection(_selection.Selected?.Cell, _selection.Destinations);
    }
}
