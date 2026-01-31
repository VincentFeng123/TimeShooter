using UnityEngine;

namespace TimeShooter
{
    public static class InputBridge
    {
        private const float InputSystemLookScale = 0.05f;

        public static Vector2 GetMoveAxis()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;
            if (keyboard.aKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed) x += 1f;
            if (keyboard.sKey.isPressed) y -= 1f;
            if (keyboard.wKey.isPressed) y += 1f;

            return new Vector2(x, y);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        public static Vector2 GetLookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null)
            {
                return Vector2.zero;
            }

            return mouse.delta.ReadValue() * InputSystemLookScale;
#else
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#endif
        }

        public static bool GetKey(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            if (TryGetKeyControl(code, out var control))
            {
                return control.isPressed;
            }
            return false;
#else
            return Input.GetKey(code);
#endif
        }

        public static bool GetKeyDown(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            if (TryGetKeyControl(code, out var control))
            {
                return control.wasPressedThisFrame;
            }
            return false;
#else
            return Input.GetKeyDown(code);
#endif
        }

        public static bool GetMouseButton(int button)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null)
            {
                return false;
            }

            if (button == 0) return mouse.leftButton.isPressed;
            if (button == 1) return mouse.rightButton.isPressed;
            if (button == 2) return mouse.middleButton.isPressed;
            return false;
#else
            return Input.GetMouseButton(button);
#endif
        }

        public static bool GetMouseButtonDown(int button)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null)
            {
                return false;
            }

            if (button == 0) return mouse.leftButton.wasPressedThisFrame;
            if (button == 1) return mouse.rightButton.wasPressedThisFrame;
            if (button == 2) return mouse.middleButton.wasPressedThisFrame;
            return false;
#else
            return Input.GetMouseButtonDown(button);
#endif
        }

        public static bool GetMouseButtonUp(int button)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null)
            {
                return false;
            }

            if (button == 0) return mouse.leftButton.wasReleasedThisFrame;
            if (button == 1) return mouse.rightButton.wasReleasedThisFrame;
            if (button == 2) return mouse.middleButton.wasReleasedThisFrame;
            return false;
#else
            return Input.GetMouseButtonUp(button);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static bool TryGetKeyControl(KeyCode code, out UnityEngine.InputSystem.Controls.KeyControl control)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null)
            {
                control = null;
                return false;
            }

            switch (code)
            {
                case KeyCode.W:
                    control = keyboard.wKey;
                    return true;
                case KeyCode.A:
                    control = keyboard.aKey;
                    return true;
                case KeyCode.S:
                    control = keyboard.sKey;
                    return true;
                case KeyCode.D:
                    control = keyboard.dKey;
                    return true;
                case KeyCode.Space:
                    control = keyboard.spaceKey;
                    return true;
                case KeyCode.LeftShift:
                    control = keyboard.leftShiftKey;
                    return true;
                case KeyCode.C:
                    control = keyboard.cKey;
                    return true;
                case KeyCode.X:
                    control = keyboard.xKey;
                    return true;
                case KeyCode.Z:
                    control = keyboard.zKey;
                    return true;
                case KeyCode.Q:
                    control = keyboard.qKey;
                    return true;
                case KeyCode.E:
                    control = keyboard.eKey;
                    return true;
                case KeyCode.F:
                    control = keyboard.fKey;
                    return true;
                case KeyCode.G:
                    control = keyboard.gKey;
                    return true;
                case KeyCode.R:
                    control = keyboard.rKey;
                    return true;
                case KeyCode.Tab:
                    control = keyboard.tabKey;
                    return true;
                case KeyCode.LeftAlt:
                    control = keyboard.leftAltKey;
                    return true;
                case KeyCode.Alpha1:
                    control = keyboard.digit1Key;
                    return true;
                case KeyCode.Alpha2:
                    control = keyboard.digit2Key;
                    return true;
                case KeyCode.Alpha3:
                    control = keyboard.digit3Key;
                    return true;
                case KeyCode.Alpha4:
                    control = keyboard.digit4Key;
                    return true;
                case KeyCode.Alpha5:
                    control = keyboard.digit5Key;
                    return true;
                default:
                    control = null;
                    return false;
            }
        }
#endif
    }
}
