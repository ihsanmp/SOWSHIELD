using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace FarmGuard
{
    /// <summary>
    /// Kontrol game yang lebih mudah dari versi asli (yang hanya memakai panah, Space/Enter, dan X):
    ///   Jalan  : A/D, panah kiri/kanan, stik kiri / D-pad gamepad
    ///   Lompat : W, panah atas, Space, Enter, tombol bawah gamepad (A)
    ///   Serang : J, K, X, klik kiri mouse (bukan di atas tombol UI), tombol kiri gamepad (X) / RT.
    ///            Tahan tombol serang untuk menyerang terus-menerus.
    ///   Menu   : Esc / Start untuk membuka/menutup popup setting di gameplay.
    ///   Jeda   : P / Select untuk pause dan continue (Esc juga melanjutkan saat dijeda).
    /// Semua tombol keyboard bekerja di semua keyboard yang terpasang.
    /// </summary>
    public static class GameInput
    {
        static InputAction _move;
        static InputAction _jump;
        static InputAction _attackKeys;
        static InputAction _attackMouse;
        static InputAction _menu;
        static InputAction _pause;

        static void Ensure()
        {
            if (_move != null)
                return;

            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Axis");
            _move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            _move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            _move.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/dpad/left").With("Positive", "<Gamepad>/dpad/right");
            _move.AddBinding("<Gamepad>/leftStick/x").WithProcessor("axisDeadzone(min=0.3)");

            _jump = new InputAction("Jump", InputActionType.Button);
            foreach (var path in new[] { "<Keyboard>/w", "<Keyboard>/upArrow", "<Keyboard>/space", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Gamepad>/buttonSouth" })
                _jump.AddBinding(path);

            _attackKeys = new InputAction("Attack", InputActionType.Button);
            foreach (var path in new[] { "<Keyboard>/j", "<Keyboard>/k", "<Keyboard>/x", "<Gamepad>/buttonWest", "<Gamepad>/rightTrigger" })
                _attackKeys.AddBinding(path);

            _attackMouse = new InputAction("AttackMouse", InputActionType.Button, "<Mouse>/leftButton");

            _menu = new InputAction("Menu", InputActionType.Button);
            _menu.AddBinding("<Keyboard>/escape");
            _menu.AddBinding("<Gamepad>/start");

            _pause = new InputAction("Pause", InputActionType.Button);
            _pause.AddBinding("<Keyboard>/p");
            _pause.AddBinding("<Gamepad>/select");

            _move.Enable();
            _jump.Enable();
            _attackKeys.Enable();
            _attackMouse.Enable();
            _menu.Enable();
            _pause.Enable();
        }

        /// <summary>P / Select gamepad: jeda atau lanjutkan permainan.</summary>
        public static bool PausePressed
        {
            get
            {
                Ensure();
                return _pause.WasPressedThisFrame();
            }
        }

        /// <summary>Arah jalan: -1 (kiri) sampai 1 (kanan).</summary>
        public static float Move
        {
            get
            {
                Ensure();
                var v = Mathf.Clamp(_move.ReadValue<float>(), -1f, 1f);
                return Mathf.Abs(v) < 0.01f ? 0f : Mathf.Sign(v);
            }
        }

        public static bool JumpPressed
        {
            get
            {
                Ensure();
                return _jump.WasPressedThisFrame();
            }
        }

        /// <summary>Tombol serang sedang ditekan/ditahan. Klik mouse di atas tombol UI tidak dihitung.</summary>
        public static bool AttackHeld
        {
            get
            {
                Ensure();
                if (_attackKeys.IsPressed())
                    return true;
                return _attackMouse.IsPressed() && !PointerOverUI();
            }
        }

        public static bool MenuPressed
        {
            get
            {
                Ensure();
                return _menu.WasPressedThisFrame();
            }
        }

        static bool PointerOverUI()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }
    }
}
