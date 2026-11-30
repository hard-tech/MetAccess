using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Entrées clavier/souris pour le mode PC (test dans l'éditeur Unity ou démonstration sur écran).
    /// Compatible avec l'Input System et avec l'ancien Input Manager.
    /// </summary>
    public static class DesktopInput
    {
        public static Vector2 Move()
        {
            Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return v;
            // Touches physiques : W/A/S/D en QWERTY = Z/Q/S/D en AZERTY.
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
#endif
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }

        public static Vector2 LookDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m != null ? m.delta.ReadValue() * 0.1f : Vector2.zero;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
#else
            return Vector2.zero;
#endif
        }

        public static bool LookHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m != null && m.rightButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(1);
#else
            return false;
#endif
        }

        public static bool ActivatePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current; var k = Keyboard.current;
            return (m != null && m.leftButton.wasPressedThisFrame) || (k != null && k.eKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }

        public static bool KeyDown(char key)
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k == null) return false;
            switch (key)
            {
                case 'b': return k.bKey.wasPressedThisFrame;
                case 'm': return k.mKey.wasPressedThisFrame;
                case 'h': return k.hKey.wasPressedThisFrame;
                case '\t': return k.tabKey.wasPressedThisFrame;
                case 'e': return k.escapeKey.wasPressedThisFrame;
            }
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            switch (key)
            {
                case 'b': return Input.GetKeyDown(KeyCode.B);
                case 'm': return Input.GetKeyDown(KeyCode.M);
                case 'h': return Input.GetKeyDown(KeyCode.H);
                case '\t': return Input.GetKeyDown(KeyCode.Tab);
                case 'e': return Input.GetKeyDown(KeyCode.Escape);
            }
            return false;
#else
            return false;
#endif
        }

        public static Vector3 MousePosition()
        {
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            return m != null ? (Vector3)m.position.ReadValue() : new Vector3(Screen.width / 2f, Screen.height / 2f);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return new Vector3(Screen.width / 2f, Screen.height / 2f);
#endif
        }
    }
}
