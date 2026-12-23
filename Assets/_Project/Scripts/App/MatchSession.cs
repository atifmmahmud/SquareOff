using KickOff.Core;
using KickOff.Input;
using KickOff.UI;
using KickOff.View;
using UnityEngine;

namespace KickOff.App
{
    /// <summary>
    /// One local match: the board, controller, HUD, contest popup and pointer input, all under one
    /// root object so <see cref="Dispose"/> removes every trace. The camera, the event system and
    /// the menu are shared and belong to <see cref="MatchBootstrapper"/>.
    /// </summary>
    public sealed class MatchSession
    {
        private readonly GameObject _root;
        private readonly BoardView _view;
        private readonly MatchController _controller;
        private readonly ContestPopupModel _popupModel;

        public MatchSession(uint seed, Camera matchCamera, System.Action backToMenu)
        {
            _root = new GameObject("Match");
            _view = new GameObject("Board").AddComponent<BoardView>();
            var view = _view;
            view.transform.SetParent(_root.transform, false);
            _controller = new MatchController(new Match(seed), view);

            var model = new HudModel();
            HudView hud = HudView.Create(model);
            hud.transform.SetParent(_root.transform, false);
            model.FinishConfirmed += _controller.FinishTurn;
            model.StartRequested += _controller.StartTurn;
            model.BackToMenuRequested += backToMenu;
            _controller.Changed += () => model.Refresh(
                _controller.State, _controller.GoalScorer, _controller.LastTurnover,
                _controller.CanFinishTurn, _controller.AwaitingStart, _controller.Notice);
            model.Refresh(_controller.State, null, null, _controller.CanFinishTurn, _controller.AwaitingStart);

            var contests = new ContestPopupModel();
            ContestPopupView popup = ContestPopupView.Create(contests);
            popup.transform.SetParent(_root.transform, false);
            // Sync first, so a new turn clears the old queue before this kick's contests join it.
            _controller.ContestsResolved += results =>
            {
                contests.Sync(_controller.State.TurnNumber, _controller.State.IsMatchOver);
                contests.Enqueue(results);
            };
            _controller.Changed += () => contests.Sync(_controller.State.TurnNumber, _controller.State.IsMatchOver);
            _popupModel = contests;

            var pointer = new GameObject("Pointer").AddComponent<PointerPress>();
            pointer.transform.SetParent(_root.transform, false);
            pointer.Pressed += position =>
            {
                // A press anywhere moves the popup on. One on the card is only for the card.
                // Ask before skipping: a card the press dismisses is gone by the time it is asked.
                if (contests.Press(popup.IsOverPopup(position)))
                    return;

                // A press on the HUD is for the HUD. A press on the pitch answers "keep playing".
                if (hud.IsOverHud(position))
                    return;

                model.Cancel();
                _controller.Press(BoardLayout.ScreenToCell(matchCamera, position));
            };
            pointer.Released += _controller.Release;
            pointer.Cancelled += _controller.CancelPress;

            // A desktop mouse hovers; a touch screen never raises this.
            var hover = new GameObject("Hover").AddComponent<PointerHover>();
            hover.transform.SetParent(_root.transform, false);
            hover.Moved += position =>
            {
                bool onPitch = position.HasValue && !hud.IsOverHud(position.Value) && !popup.IsOverPopup(position.Value);
                _controller.Hover(onPitch ? BoardLayout.ScreenToCell(matchCamera, position.Value) : null);
            };
        }

        /// <summary>Call once a frame. Input is processed before Update, so a press locks the direction on screen.</summary>
        public void Tick(float deltaTime, float unscaledDeltaTime)
        {
            _controller.Tick(deltaTime);
            _controller.TickCue(unscaledDeltaTime);
            // Unscaled and cosmetic: the state is already final.
            _view.Tick(unscaledDeltaTime);
            // Unscaled, so the popup moves on even if time scale is ever changed.
            _popupModel.Tick(unscaledDeltaTime);
        }

        /// <summary>Removes the match and everything it made.</summary>
        public void Dispose()
        {
            _view.Settle();
            Object.Destroy(_root);
        }
    }
}
