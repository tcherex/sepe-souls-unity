using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Tcherex.SepeSouls
{
    /// <summary>
    /// Controles padronizados da Tcherex. Teclado: setas/WASD movem, ↑/W pula, Z/Espaço ataca e interage,
    /// X/Shift esquiva, C bebe o frasco, Esc pausa, R reinicia. Controle (gamepad): analógico/direcional,
    /// A pula, X ataca, B esquiva, Y cura, Start pausa, Select reinicia.
    /// Funciona com o Input System novo (padrão da Unity 6) e com o Input Manager antigo.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        static Keyboard Kb => Keyboard.current;
        static Gamepad Pad => Gamepad.current;

        static bool Held(params Key[] keys)
        {
            var kb = Kb;
            if (kb == null) return false;
            foreach (var k in keys) if (kb[k].isPressed) return true;
            return false;
        }

        static bool Down(params Key[] keys)
        {
            var kb = Kb;
            if (kb == null) return false;
            foreach (var k in keys) if (kb[k].wasPressedThisFrame) return true;
            return false;
        }

        public static float MoveX
        {
            get
            {
                float x = (Held(Key.RightArrow, Key.D) ? 1f : 0f) - (Held(Key.LeftArrow, Key.A) ? 1f : 0f);
                var pad = Pad;
                if (pad != null)
                {
                    float s = pad.leftStick.ReadValue().x;
                    if (Mathf.Abs(s) > 0.35f) x = Mathf.Sign(s);
                    if (pad.dpad.right.isPressed) x = 1f;
                    if (pad.dpad.left.isPressed) x = -1f;
                }
                return x;
            }
        }

        public static bool JumpPressed => Down(Key.UpArrow, Key.W) || (Pad != null && Pad.buttonSouth.wasPressedThisFrame);
        public static bool JumpHeld => Held(Key.UpArrow, Key.W) || (Pad != null && Pad.buttonSouth.isPressed);
        public static bool ActionPressed => Down(Key.Z, Key.Space) || (Pad != null && Pad.buttonWest.wasPressedThisFrame);
        public static bool DodgePressed => Down(Key.X, Key.LeftShift, Key.RightShift) || (Pad != null && Pad.buttonEast.wasPressedThisFrame);
        public static bool HealPressed => Down(Key.C) || (Pad != null && Pad.buttonNorth.wasPressedThisFrame);
        public static bool PausePressed => Down(Key.Escape) || (Pad != null && Pad.startButton.wasPressedThisFrame);
        public static bool RestartPressed => Down(Key.R) || (Pad != null && Pad.selectButton.wasPressedThisFrame);
        public static bool ConfirmPressed => Down(Key.Space, Key.Z, Key.Enter) || (Pad != null && (Pad.buttonSouth.wasPressedThisFrame || Pad.startButton.wasPressedThisFrame));
        public static bool TogglePressed => Down(Key.T);
        public static bool DebugKey(int n) => Debug.isDebugBuild || Application.isEditor
            ? n == 1 ? Down(Key.F1) : n == 2 ? Down(Key.F2) : n == 3 ? Down(Key.F3) : n == 4 && Down(Key.F4)
            : false;
#else
        static bool Held(params KeyCode[] keys) { foreach (var k in keys) if (Input.GetKey(k)) return true; return false; }
        static bool Down(params KeyCode[] keys) { foreach (var k in keys) if (Input.GetKeyDown(k)) return true; return false; }

        public static float MoveX =>
            (Held(KeyCode.RightArrow, KeyCode.D) ? 1f : 0f) - (Held(KeyCode.LeftArrow, KeyCode.A) ? 1f : 0f);
        public static bool JumpPressed => Down(KeyCode.UpArrow, KeyCode.W);
        public static bool JumpHeld => Held(KeyCode.UpArrow, KeyCode.W);
        public static bool ActionPressed => Down(KeyCode.Z, KeyCode.Space);
        public static bool DodgePressed => Down(KeyCode.X, KeyCode.LeftShift, KeyCode.RightShift);
        public static bool HealPressed => Down(KeyCode.C);
        public static bool PausePressed => Down(KeyCode.Escape);
        public static bool RestartPressed => Down(KeyCode.R);
        public static bool ConfirmPressed => Down(KeyCode.Space, KeyCode.Z, KeyCode.Return);
        public static bool TogglePressed => Down(KeyCode.T);
        public static bool DebugKey(int n) => Debug.isDebugBuild || Application.isEditor
            ? n == 1 ? Down(KeyCode.F1) : n == 2 ? Down(KeyCode.F2) : n == 3 ? Down(KeyCode.F3) : n == 4 && Down(KeyCode.F4)
            : false;
#endif
    }
}
