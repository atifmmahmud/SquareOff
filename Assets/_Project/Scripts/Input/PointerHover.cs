using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KickOff.Input
{
    /// <summary>
    /// Reports where a desktop mouse is, in screen pixels, while it is over the window, and null when
    /// it is not. Touch has no hover: nothing is reported until the mouse has really moved, and a touch
    /// takes the hover away again, so a phone never shows one. It reads the position only; presses
    /// are <see cref="PointerPress"/>'s.
    /// </summary>
    public sealed class PointerHover : MonoBehaviour
    {
        private bool _moved;
        private bool _reported;
        private Vector2 _last;

        /// <summary>Raised when the hovered position changes. Null means no hover.</summary>
        public event Action<Vector2?> Moved;

        private void Update()
        {
            Mouse mouse = Mouse.current;
            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
                _moved = false;
            else if (mouse != null && mouse.delta.ReadValue() != Vector2.zero)
                _moved = true;

            Vector2? position = null;
            if (_moved && mouse != null && Application.isFocused)
            {
                Vector2 p = mouse.position.ReadValue();
                if (p.x >= 0f && p.y >= 0f && p.x < Screen.width && p.y < Screen.height)
                    position = p;
            }

            if (position.HasValue ? (_reported && position.Value == _last) : !_reported)
                return;

            _reported = position.HasValue;
            if (position.HasValue)
                _last = position.Value;
            Moved?.Invoke(position);
        }

        private void OnDisable()
        {
            if (_reported)
            {
                _reported = false;
                Moved?.Invoke(null);
            }
        }
    }
}
