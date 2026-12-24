using KickOff.UI;
using KickOff.View;
using UnityEngine;

namespace KickOff.App
{
    /// <summary>
    /// The only object in the scene. Builds the camera and the main menu once, then composes a
    /// <see cref="MatchSession"/> on Play local and tears it down when the player leaves it.
    /// </summary>
    public sealed class MatchBootstrapper : MonoBehaviour
    {
        private const uint Seed = 1;

        // Pitch, docs/art/STYLE.md. It also hides any hairline between tiles.
        private static readonly Color PitchColour = new Color32(0x0f, 0x51, 0x32, 0xff);

        private Camera _camera;
        private MenuModel _menu;
        private MatchSession _session;

        // Lives as long as the page: the first-turn hints are shown once per session, in memory only.
        private readonly HintModel _hints = new HintModel();

        private void Start()
        {
            _camera = CreateCamera();
            _menu = new MenuModel();
            _menu.PlayLocalRequested += StartMatch;
            _menu.MatchLeft += EndMatch;
            MenuView.Create(_menu);
        }

        private void OnDestroy()
        {
            if (_menu != null)
            {
                _menu.PlayLocalRequested -= StartMatch;
                _menu.MatchLeft -= EndMatch;
            }

            EndMatch();
        }

        private void StartMatch()
        {
            // The menu was clicked once and is now hidden, so there is never a match to replace.
            EndMatch();
            _session = new MatchSession(
                Seed, _camera, _menu.LeaveMatch, _menu.OpenHelpInMatch, () => _menu.BlocksPitch, _hints);
        }

        private void EndMatch()
        {
            _session?.Dispose();
            _session = null;
        }

        private void Update() => _session?.Tick(Time.deltaTime, Time.unscaledDeltaTime);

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
