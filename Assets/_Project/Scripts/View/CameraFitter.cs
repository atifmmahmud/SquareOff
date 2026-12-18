using UnityEngine;

namespace KickOff.View
{
    /// <summary>Refits the camera when the screen changes shape (resize, rotation, fullscreen).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFitter : MonoBehaviour
    {
        private Camera _camera;
        private float _aspect;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            Fit();
        }

        private void LateUpdate() => Fit();

        private void Fit()
        {
            float aspect = _camera.aspect;
            // A minimised or zero-sized canvas has no usable aspect.
            if (aspect == _aspect || !(aspect > 0f) || float.IsInfinity(aspect))
                return;

            _aspect = aspect;
            _camera.orthographicSize = CameraFit.OrthographicSize(aspect);
        }
    }
}
