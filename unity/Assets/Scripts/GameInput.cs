#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define GD_NEW_INPUT
#endif
using UnityEngine;
#if GD_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace GoldenDungeons
{
    /// <summary>
    /// Ввод, который работает и со старым Input Manager, и с новым Input System.
    /// </summary>
    public static class GameInput
    {
#if GD_NEW_INPUT
        static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
        static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (Held(Key.W) || Held(Key.UpArrow)) v.y += 1f;
                if (Held(Key.S) || Held(Key.DownArrow)) v.y -= 1f;
                if (Held(Key.D) || Held(Key.RightArrow)) v.x += 1f;
                if (Held(Key.A) || Held(Key.LeftArrow)) v.x -= 1f;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool AttackHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool AimHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool DodgeDown => Down(Key.Space) || Down(Key.LeftShift);
        public static bool PotionDown => Down(Key.Q);
        public static bool InteractDown => Down(Key.E);
        public static bool PauseDown => Down(Key.Escape) || Down(Key.P);
        public static bool MapHeld => Held(Key.Tab) || Held(Key.M);
        public static bool ArtifactDown(int i) => i == 0 ? Down(Key.Digit1) : i == 1 ? Down(Key.Digit2) : Down(Key.Digit3);
#else
        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 MousePosition => Input.mousePosition;
        public static bool AttackHeld => Input.GetMouseButton(0);
        public static bool AimHeld => Input.GetMouseButton(1);
        public static bool DodgeDown => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
        public static bool PotionDown => Input.GetKeyDown(KeyCode.Q);
        public static bool InteractDown => Input.GetKeyDown(KeyCode.E);
        public static bool PauseDown => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        public static bool MapHeld => Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.M);
        public static bool ArtifactDown(int i) => Input.GetKeyDown(i == 0 ? KeyCode.Alpha1 : i == 1 ? KeyCode.Alpha2 : KeyCode.Alpha3);
#endif
    }
}
