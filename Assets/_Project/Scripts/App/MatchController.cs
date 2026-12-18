using System;
using KickOff.Core;
using KickOff.Input;
using KickOff.View;

namespace KickOff.App
{
    /// <summary>
    /// Turns a press on the pitch into a selection or a move, then redraws the board.
    /// The rules are all in Core: this only passes things along.
    /// </summary>
    public sealed class MatchController
    {
        private readonly MatchState _state;
        private readonly BoardView _view;
        private readonly PieceSelection _selection = new PieceSelection();

        public MatchController(MatchState state, BoardView view)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _view = view != null ? view : throw new ArgumentNullException(nameof(view));
            _view.Show(_state);
        }

        /// <param name="cell">The pressed cell, or null for a press off the pitch.</param>
        public void Press(Cell? cell)
        {
            MoveCommand? move = _selection.Press(_state, cell);
            if (move.HasValue)
            {
                move.Value.Apply(_state);
                _view.Show(_state);
            }

            _view.ShowSelection(_selection.Selected?.Cell, _selection.Destinations);
        }
    }
}
