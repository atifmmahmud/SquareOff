using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace KickOff.Input
{
    /// <summary>Reports where the mouse, a finger or a pen goes down, in screen pixels, and when it lifts or is taken away.</summary>
    public sealed class PointerPress : MonoBehaviour
    {
        private InputAction _press;

        public event Action<Vector2> Pressed;

        /// <summary>The player lifted the press.</summary>
        public event Action Released;

        /// <summary>
        /// The press ended without the player lifting it: the game lost focus or the touch
        /// was cancelled. May be raised when nothing is pressed.
        /// </summary>
        public event Action Cancelled;

        private void Awake()
        {
            _press = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
            _press.performed += OnPerformed;
            _press.canceled += OnCanceled;
        }

        private void OnEnable() => _press.Enable();

        private void OnDisable() => _press.Disable();

        private void OnDestroy() => _press.Dispose();

        // The position is read from the device that pressed, not from whichever moved last.
        private void OnPerformed(InputAction.CallbackContext context)
        {
            if (context.control.device is Pointer pointer)
                Pressed?.Invoke(pointer.position.ReadValue());
        }

        // The Input System also ends a press, as if released, when the game loses focus.
        private void OnCanceled(InputAction.CallbackContext context)
        {
            // A touch screen's press is its primary touch's, which says how it ended.
            bool touchCancelled = context.control.device is Touchscreen screen
                && screen.primaryTouch.phase.ReadValue() == TouchPhase.Canceled;

            if (Application.isFocused && !touchCancelled)
                Released?.Invoke();
            else
                Cancelled?.Invoke();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                Cancelled?.Invoke();
        }
    }
}
