using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KickOff.Input
{
    /// <summary>Reports where the mouse, a finger or a pen goes down, in screen pixels.</summary>
    public sealed class PointerPress : MonoBehaviour
    {
        private InputAction _press;

        public event Action<Vector2> Pressed;

        private void Awake()
        {
            _press = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
            _press.performed += OnPerformed;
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
    }
}
