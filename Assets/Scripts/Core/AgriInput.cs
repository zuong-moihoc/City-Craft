using UnityEngine;
using UnityEngine.InputSystem;

namespace AgriSkyline3D.Core
{
    /// <summary>
    /// Unified wrapper over Unity's Input System package (Keyboard.current / Mouse.current),
    /// replacing legacy UnityEngine.Input calls.
    /// </summary>
    public static class AgriInput
    {
        public static Vector3 MousePosition
        {
            get
            {
                var mouse = Mouse.current;
                if (mouse == null) return Vector3.zero;
                Vector2 p = mouse.position.ReadValue();
                return new Vector3(p.x, p.y, 0f);
            }
        }

        public static bool GetMouseButton(int button)
        {
            var ctrl = GetMouseControl(button);
            return ctrl != null && ctrl.isPressed;
        }

        public static bool GetMouseButtonDown(int button)
        {
            var ctrl = GetMouseControl(button);
            return ctrl != null && ctrl.wasPressedThisFrame;
        }

        public static bool GetMouseButtonUp(int button)
        {
            var ctrl = GetMouseControl(button);
            return ctrl != null && ctrl.wasReleasedThisFrame;
        }

        /// <summary>
        /// Normalized scroll delta matching legacy Input.GetAxis("Mouse ScrollWheel") scale (~0.1 per notch).
        /// </summary>
        public static float GetMouseScroll()
        {
            var mouse = Mouse.current;
            if (mouse == null) return 0f;
            return mouse.scroll.ReadValue().y / 1200f;
        }

        public static float GetHorizontalAxisRaw()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0f;
            float val = 0f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) val += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) val -= 1f;
            return val;
        }

        public static float GetVerticalAxisRaw()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0f;
            float val = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) val += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) val -= 1f;
            return val;
        }

        public static bool GetKey(Key key)
        {
            var kb = Keyboard.current;
            return kb != null && kb[key].isPressed;
        }

        public static bool GetKeyDown(Key key)
        {
            var kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame;
        }

        public static bool IsCtrlHeld()
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            return kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed ||
                   kb.leftMetaKey.isPressed || kb.rightMetaKey.isPressed;
        }

        public static bool IsShiftHeld()
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
        }

        public static bool IsAltHeld()
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            return kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
        }

        private static UnityEngine.InputSystem.Controls.ButtonControl GetMouseControl(int button)
        {
            var mouse = Mouse.current;
            if (mouse == null) return null;
            return button switch
            {
                0 => mouse.leftButton,
                1 => mouse.rightButton,
                2 => mouse.middleButton,
                _ => null
            };
        }
    }
}
