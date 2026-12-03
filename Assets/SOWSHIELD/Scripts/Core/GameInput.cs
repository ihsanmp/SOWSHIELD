using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace SowShield
{
    /// <summary>
    /// Kontrol game yang lebih mudah dari versi asli (yang hanya memakai panah, Space/Enter, dan X):
    ///   Jalan  : A/D, panah kiri/kanan, stik kiri / D-pad gamepad
    ///   Lompat : W, panah atas, Space, Enter, tombol bawah gamepad (A)
    ///   Serang : J, K, X, klik kiri mouse (bukan di atas tombol UI), tombol kiri gamepad (X) / RT.
    ///            Tahan tombol serang untuk menyerang terus-menerus.
    ///   Jeda   : P / Esc (Select / Start gamepad) membuka/menutup menu pause; Settings ada di dalamnya.
    ///   Senjata: klik kanan mouse/trackpad atau RB gamepad mengganti pedang &lt;-&gt; busur; busur dibidik dengan
    ///            kursor mouse atau stik kanan gamepad.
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
        static InputAction _switch;
        static InputAction _magic;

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

            _switch = new InputAction("SwitchWeapon", InputActionType.Button);
            _switch.AddBinding("<Mouse>/rightButton");
            _switch.AddBinding("<Gamepad>/rightShoulder");

            _magic = new InputAction("Magic", InputActionType.Button);
            _magic.AddBinding("<Keyboard>/q");
            _magic.AddBinding("<Gamepad>/buttonNorth");

            _move.Enable();
            _magic.Enable();
            _switch.Enable();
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

        /// <summary>Klik kanan mouse/trackpad atau RB gamepad: ganti pedang &lt;-&gt; busur.</summary>
        public static bool SwitchWeaponPressed
        {
            get
            {
                Ensure();
                return _switch.WasPressedThisFrame();
            }
        }

        /// <summary>Q / tombol Y gamepad: lepaskan MAGIC (ulti ledakan).</summary>
        public static bool MagicPressed
        {
            get
            {
                Ensure();
                return _magic.WasPressedThisFrame();
            }
        }

        /// <summary>Stik kanan gamepad (untuk membidik busur), nol bila tidak ada gamepad.</summary>
        public static Vector2 AimStick => Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;

        /// <summary>Mouse bergerak di frame ini (bidikan kembali mengikuti kursor).</summary>
        public static bool MouseMoved => Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.01f;

        /// <summary>Posisi kursor mouse di layar (piksel).</summary>
        public static Vector2 MouseScreen => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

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
