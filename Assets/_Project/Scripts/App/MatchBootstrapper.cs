using KickOff.Core;
using KickOff.Input;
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
        // Nothing draws on the seed yet: there are no contests.
        private const uint Seed = 1;

        // Pitch, docs/art/STYLE.md. It also hides any hairline between tiles.
        private static readonly Color PitchColour = new Color32(0x0f, 0x51, 0x32, 0xff);

        private void Start()
        {
            Camera matchCamera = CreateCamera();
            var view = new GameObject("Board").AddComponent<BoardView>();
            var controller = new MatchController(MatchState.NewMatch(Seed), view);

            var pointer = new GameObject("Pointer").AddComponent<PointerPress>();
            pointer.Pressed += position => controller.Press(BoardLayout.ScreenToCell(matchCamera, position));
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
