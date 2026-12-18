using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KickOff.Input
{
    /// <summary>Reports where the mouse, a finger or a pen goes down, in screen pixels, and when it lifts.</summary>
    public sealed class PointerPress : MonoBehaviour
    {
        private InputAction _press;

        public event Action<Vector2> Pressed;

        /// <summary>The press ended. The Input System also ends it if the game loses focus.</summary>
        public event Action Released;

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

        private void OnCanceled(InputAction.CallbackContext context) => Released?.Invoke();
    }
}
