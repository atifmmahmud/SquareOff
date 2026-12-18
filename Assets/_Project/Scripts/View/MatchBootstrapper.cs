using KickOff.Core;
using UnityEngine;

namespace KickOff.View
{
    /// <summary>
    /// The only object in the match scene. Composes the camera, the match and the board when
    /// the scene starts.
    /// </summary>
    public sealed class MatchBootstrapper : MonoBehaviour
    {
        // Nothing draws on the seed yet: there are no contests and no interaction.
        private const uint Seed = 1;

        // Pitch, docs/art/STYLE.md. It also hides any hairline between tiles.
        private static readonly Color PitchColour = new Color32(0x0f, 0x51, 0x32, 0xff);

        private void Start()
        {
            CreateCamera();
            new GameObject("Board").AddComponent<BoardView>().Show(MatchState.NewMatch(Seed));
        }

        private static void CreateCamera()
        {
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = PitchColour;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.gameObject.AddComponent<CameraFitter>();
        }
    }
}
