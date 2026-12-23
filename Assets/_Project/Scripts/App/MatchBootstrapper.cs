using KickOff.Core;
using KickOff.Input;
using KickOff.UI;
using KickOff.View;
using UnityEngine;

namespace KickOff.App
{
    /// <summary>
    /// The only object in the match scene. Composes the camera, the match, the board and the
    /// pointer input when the scene starts.
    /// </summary>
    public sealed class MatchBootstrapper : MonoBehaviour
    {
        private const uint Seed = 1;

        // Pitch, docs/art/STYLE.md. It also hides any hairline between tiles.
        private static readonly Color PitchColour = new Color32(0x0f, 0x51, 0x32, 0xff);

        private MatchController _controller;
        private ContestPopupModel _popupModel;

        private void Start()
        {
            Camera matchCamera = CreateCamera();
            var view = new GameObject("Board").AddComponent<BoardView>();
            _controller = new MatchController(new Match(Seed), view);

            var model = new HudModel();
            HudView hud = HudView.Create(model);
            model.FinishConfirmed += _controller.FinishTurn;
            model.StartRequested += _controller.StartTurn;
            _controller.Changed += () => model.Refresh(
                _controller.State, _controller.GoalScorer, _controller.LastTurnover,
                _controller.CanFinishTurn, _controller.AwaitingStart);
            model.Refresh(_controller.State, null, null, _controller.CanFinishTurn, _controller.AwaitingStart);

            var contests = new ContestPopupModel();
            ContestPopupView popup = ContestPopupView.Create(contests);
            // Sync first, so a new turn clears the old queue before this kick's contests join it.
            _controller.ContestsResolved += results =>
            {
                contests.Sync(_controller.State.TurnNumber, _controller.State.IsMatchOver);
                contests.Enqueue(results);
            };
            _controller.Changed += () => contests.Sync(_controller.State.TurnNumber, _controller.State.IsMatchOver);
            _popupModel = contests;

            var pointer = new GameObject("Pointer").AddComponent<PointerPress>();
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
        }

        // Input is processed before Update, so a press locks the direction that is on screen.
        private void Update()
        {
            _controller?.Tick(Time.deltaTime);
            // Unscaled, so the popup moves on even if time scale is ever changed.
            _popupModel?.Tick(Time.unscaledDeltaTime);
        }

        private static Camera CreateCamera()
        {
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PitchColour;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.gameObject.AddComponent<CameraFitter>();
            return camera;
        }
    }
}
