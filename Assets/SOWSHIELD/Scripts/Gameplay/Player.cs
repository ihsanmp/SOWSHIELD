using UnityEngine;
using UnityEngine.SceneManagement;

namespace SowShield
{
    /// <summary>
    /// Port dari Player1.tres.gd. Semua angka dalam piksel Godot per detik, dikonversi lewat Px.
    /// Kontrol: A/D atau panah = jalan, W/↑/Space = lompat, J/X/klik kiri = serang (tahan untuk terus menyerang).
    /// Klik kanan / RB mengganti pedang &lt;-&gt; busur. Busur dibidik dengan kursor (gamepad: stik kanan, tanpa stik ke
    /// arah hadap); tombol serang menembakkan panah (Arrow). Sama dengan versi web (Player1.tres.gd).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Player : MonoBehaviour
    {
        [Header("Statistik (seperti di game asli)")]
        public int speed = 150;
        public int gravity = 1000;
        public int jumpForce = -490; // asli -400; lompatan ~120 px (tinggi = v^2 / 2g)
        public int atk = 10;
        public int maxHp = 50; // asli 30 (3 hati); 5 hati supaya tidak mudah mati
        public int armor = 5;

        [Header("Referensi")]
        public SpriteAnim sprite;
        public HeartBar hpBar;
        public GodotTimer attackTimer;
        [Tooltip("AttackArea: kotak di sekitar pemain (tidak ikut berbalik arah).")]
        public AreaBox attackArea = new AreaBox { centerPx = new Vector2(1.5f, -4f), sizePx = new Vector2(77.01f, 53.98f) };

        [Header("Efek suara (Audio/sfx_*.wav: ayunan dan kena dari Kenney CC0, sakit sintesis)")]
        public AudioSource sfxSource;
        public AudioClip swingClip;
        public AudioClip hitClip;
        [Tooltip("Kena musuh tanpa zirah (prajurit biasa).")]
        public AudioClip hitFleshClip;
        [Tooltip("Pedang mengenai monster (goblin, skeleton, mushroom, giant goblin).")]
        public AudioClip hitMonsterClip;
        public AudioClip hurtClip;

        public enum Weapon
        {
            Sword,
            Bow
        }

        [Header("Busur (senjata kedua, gambar dari alat/buat_busur.py di proyek web)")]
        public SpriteRenderer bow;
        [Tooltip("Lengan yang memegang busur (gambar asli pemain tidak punya pose memegang senjata).")]
        public SpriteRenderer arm;
        public Sprite arrowSprite;
        public TMPro.TMP_Text weaponLabel;
        [Tooltip("Tengah bahu pemain (piksel). Lengan keluar dari bahu sisi depan (ke arah bidikan).")]
        public Vector2 shoulderPx = new Vector2(3.33f, -5f);
        public float shoulderSidePx = 5f;
        [Tooltip("Dari bahu ke tengah tangan, tempat busur dipegang (piksel).")]
        public float armLengthPx = 9.5f;
        public float arrowSpeedPx = 700f;
        public float bowCooldown = 0.55f;
        [Tooltip("Damage panah = atk x angka ini (paling kecil 1).")]
        public float bowDamageScale = 0.6f;

        public Weapon CurrentWeapon { get; private set; }

        public int CurrentHp { get; private set; }

        Rigidbody2D _body;
        ContactFilter2D _floorFilter;
        bool _jumpQueued;
        bool _attackQueued;
        bool _gameOver;
        bool _regenActive;
        float _regenLeft;
        Vector2 _aim = Vector2.right;
        bool _aimByStick;
        float _bowCooldownLeft;
        static Texture2D _crosshair;

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f; // gravitasi dihitung manual seperti di Godot
            _floorFilter = new ContactFilter2D { useNormalAngle = true, minNormalAngle = 60f, maxNormalAngle = 120f, useTriggers = false };
        }

        void Start()
        {
            CurrentHp = maxHp;
            if (hpBar)
            {
                hpBar.SetMaxHp(maxHp);
                hpBar.SetHp(CurrentHp);
            }
            if (sprite)
                sprite.Finished += OnAnimatedSpriteAnimationFinished;
            UpdateWeaponUI();
        }

        void OnDestroy() => Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);

        bool IsOnFloor() => _body.IsTouching(_floorFilter);

        /// <summary>Sedang menapak lantai (dipakai BridgeSag).</summary>
        public bool IsGrounded => _body != null && IsOnFloor();

        void Update()
        {
            // Kontrol baru (lihat GameInput): lompat dengan W/↑/Space/Enter/gamepad,
            // serang dengan J/K/X/klik kiri/gamepad, dan cukup ditahan untuk menyerang terus.
            if (PauseMenu.IsPaused || MathQuiz.BlocksInput || UpgradePanel.BlocksInput)
            {
                // Tombol yang ditekan selama jeda tidak dijalankan setelah permainan dilanjutkan.
                _jumpQueued = false;
                _attackQueued = false;
                return;
            }
            if (GameInput.SwitchWeaponPressed)
                ToggleWeapon();
            if (CurrentWeapon == Weapon.Bow)
                UpdateAim();
            if (GameInput.JumpPressed)
                _jumpQueued = true;
            if (GameInput.AttackHeld)
                _attackQueued = true;

            if (_regenActive)
            {
                _regenLeft -= Time.deltaTime;
                if (_regenLeft <= 0f)
                {
                    _regenLeft += 0.2f;
                    OnRegenTick();
                }
            }
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            var velocity = _body.linearVelocity;
            HandleMovement(ref velocity, dt);
            HandleJump(ref velocity);
            if (CurrentWeapon == Weapon.Bow)
                HandleBow(dt);
            else
                HandleAttack();
            _body.linearVelocity = velocity;
            attackArea.Step(transform, _body);
        }

        void HandleMovement(ref Vector2 velocity, float dt)
        {
            var direction = GameInput.Move;
            velocity.x = direction * Px.U(speed);

            var onFloor = IsOnFloor();
            if (sprite && sprite.Animation != "attack")
            {
                if (direction != 0f)
                {
                    sprite.FlipH = direction < 0f;
                    if (onFloor)
                        sprite.Play("run");
                }
                else if (onFloor)
                {
                    sprite.Play("idle");
                }
            }

            if (!onFloor)
                velocity.y -= Px.U(gravity) * dt;
            else if (velocity.y < 0f)
                velocity.y = -0.1f; // tetap menempel ke lantai (Godot: velocity.y = 0)
        }

        void HandleJump(ref Vector2 velocity)
        {
            if (_jumpQueued && IsOnFloor())
                velocity.y = -Px.U(jumpForce);
            _jumpQueued = false;
        }

        void HandleAttack()
        {
            if (_attackQueued && attackTimer && attackTimer.IsStopped)
            {
                sprite.Play("attack");
                attackArea.Monitoring = true;
                attackTimer.StartTimer();
                PlaySfx(swingClip, 0.4f);
            }
            _attackQueued = false;
        }

        // ------------------------------------------------------------------ busur

        void ToggleWeapon()
        {
            CurrentWeapon = CurrentWeapon == Weapon.Sword ? Weapon.Bow : Weapon.Sword;
            if (CurrentWeapon == Weapon.Bow && sprite && sprite.Animation == "attack")
            {
                attackArea.Monitoring = false;
                sprite.Play("idle");
            }
            UpdateWeaponUI();
        }

        void UpdateWeaponUI()
        {
            var isBow = CurrentWeapon == Weapon.Bow;
            if (bow)
                bow.enabled = isBow;
            if (arm)
                arm.enabled = isBow;
            if (weaponLabel)
                weaponLabel.text = (isBow ? "WEAPON: BOW" : "WEAPON: SWORD") + "   (Right-click / RB)";
            if (isBow)
                Cursor.SetCursor(Crosshair(), new Vector2(15f, 15f), CursorMode.Auto);
            else
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        /// <summary>Kursor bidik 31x31: tanda tambah krem dengan garis tepi gelap dan titik tengah kosong.</summary>
        static Texture2D Crosshair()
        {
            if (_crosshair != null)
                return _crosshair;
            const int size = 31, mid = 15;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color(0f, 0f, 0f, 0f);
            var dark = new Color32(0x3a, 0x1a, 0x08, 0xff);
            var light = new Color32(0xff, 0xf1, 0xd0, 0xff);
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);
            for (var i = 3; i < size - 3; i++)
            {
                if (Mathf.Abs(i - mid) < 4)
                    continue;
                for (var t = -2; t <= 2; t++)
                {
                    tex.SetPixel(i, mid + t, Mathf.Abs(t) == 2 ? dark : light);
                    tex.SetPixel(mid + t, i, Mathf.Abs(t) == 2 ? dark : light);
                }
            }
            tex.Apply();
            _crosshair = tex;
            return tex;
        }

        /// <summary>Bahu sisi depan, relatif terhadap pemain (satuan dunia).</summary>
        Vector2 ShoulderLocal() =>
            Px.Local(shoulderPx.x + (_aim.x >= 0f ? shoulderSidePx : -shoulderSidePx), shoulderPx.y);

        Vector2 BowOrigin() => (Vector2)transform.position + ShoulderLocal();

        void UpdateAim()
        {
            var stick = GameInput.AimStick;
            if (stick.magnitude > 0.35f)
            {
                _aim = stick.normalized;
                _aimByStick = true;
            }
            else
            {
                if (GameInput.MouseMoved)
                    _aimByStick = false;
                if (!_aimByStick && Camera.main != null)
                {
                    var world = (Vector2)Camera.main.ScreenToWorldPoint(GameInput.MouseScreen);
                    var toMouse = world - BowOrigin();
                    if (toMouse.magnitude > Px.U(4f))
                        _aim = toMouse.normalized;
                }
                else if (_aimByStick && GameInput.Move != 0f)
                {
                    _aim = new Vector2(GameInput.Move, 0f);
                }
            }
            var shoulder = ShoulderLocal();
            var angle = Quaternion.Euler(0f, 0f, Mathf.Atan2(_aim.y, _aim.x) * Mathf.Rad2Deg);
            if (arm)
            {
                arm.transform.localPosition = shoulder;
                arm.transform.localRotation = angle;
            }
            if (bow)
            {
                bow.transform.localPosition = shoulder + _aim * Px.U(armLengthPx);
                bow.transform.localRotation = angle;
            }
            if (sprite)
                sprite.FlipH = _aim.x < 0f;
        }

        void HandleBow(float dt)
        {
            _bowCooldownLeft = Mathf.Max(_bowCooldownLeft - dt, 0f);
            if (_attackQueued && _bowCooldownLeft <= 0f)
            {
                _bowCooldownLeft = bowCooldown;
                Shoot();
            }
            _attackQueued = false;
        }

        void Shoot()
        {
            var go = new GameObject("Arrow");
            go.transform.position = BowOrigin() + _aim * Px.U(armLengthPx + 6f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite;
            sr.sortingOrder = bow ? bow.sortingOrder + 10 : 45;
            var arrow = go.AddComponent<Arrow>();
            arrow.velocity = _aim * Px.U(arrowSpeedPx);
            arrow.damage = Mathf.Max(1, Mathf.FloorToInt(atk * bowDamageScale + 0.5f));
            arrow.shooter = this;
            if (sfxSource && swingClip)
            {
                sfxSource.pitch = Random.Range(1.3f, 1.45f);
                sfxSource.PlayOneShot(swingClip, 0.4f * GameSettings.Sfx / 100f);
            }
        }

        /// <summary>Dipanggil Arrow saat panah mengenai musuh: suara kena sesuai jenis musuh.</summary>
        public void OnArrowHit(EnemyBase enemy)
        {
            if (enemy.monster)
                PlaySfx(hitMonsterClip, 0.7f);
            else if (enemy.armored)
                PlaySfx(hitClip, 0.63f);
            else
                PlaySfx(hitFleshClip, 0.7f);
        }

        void OnAnimatedSpriteAnimationFinished()
        {
            if (sprite.Animation != "attack")
                return;
            var hitArmor = false;
            var hitFlesh = false;
            var hitMonster = false;
            foreach (var body in attackArea.OverlappingBodies(transform, _body))
            {
                var enemy = body.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    Debug.Log("Serang musuh (polling): " + enemy.name);
                    enemy.TakeDamage(atk);
                    if (enemy.monster)
                        hitMonster = true;
                    else if (enemy.armored)
                        hitArmor = true;
                    else
                        hitFlesh = true;
                }
            }
            if (hitArmor)
                PlaySfx(hitClip, 0.63f);
            if (hitFlesh)
                PlaySfx(hitFleshClip, 0.7f);
            if (hitMonster)
                PlaySfx(hitMonsterClip, 0.7f);
            attackArea.Monitoring = false;
            sprite.Play("idle");
        }

        void PlaySfx(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null)
                return;
            sfxSource.pitch = Random.Range(0.92f, 1.08f);
            sfxSource.PlayOneShot(clip, volume * GameSettings.Sfx / 100f);
        }

        public void TakeDamage(int amount)
        {
            var reduction = 1f - armor * 0.05f;
            if (reduction < 0.5f)
                reduction = 0.5f;
            var reduced = (int)(amount * reduction);
            if (reduced < 1)
                reduced = 1;
            CurrentHp -= reduced;
            if (hpBar)
                hpBar.SetHp(CurrentHp);
            PlaySfx(hurtClip, 0.7f);
            Debug.Log("Player kena serang: -" + reduced);
            if (CurrentHp <= 0)
                GameOver();
        }

        void GameOver()
        {
            if (_gameOver)
                return;
            _gameOver = true;
            SceneManager.LoadScene(SceneNames.GameOver);
        }

        public void UpgradeStat(string statName, int value)
        {
            switch (statName)
            {
                case "atk":
                    atk += value;
                    break;
                case "max_hp":
                    maxHp += value;
                    CurrentHp += value;
                    // Ikon hati ikut bertambah: +5 HP = setengah hati.
                    if (hpBar)
                    {
                        hpBar.SetMaxHp(maxHp);
                        hpBar.SetHp(CurrentHp);
                    }
                    break;
                case "armor":
                    armor += value;
                    break;
            }
        }

        public void HealFull()
        {
            CurrentHp = maxHp;
            if (hpBar)
                hpBar.SetHp(CurrentHp);
            Debug.Log("Player regen HP full (peace time)");
        }

        public void HealGradual()
        {
            if (_regenActive)
                return;
            _regenActive = true;
            _regenLeft = 0.2f;
        }

        void OnRegenTick()
        {
            if (CurrentHp < maxHp)
            {
                CurrentHp += 1;
                if (hpBar)
                    hpBar.SetHp(CurrentHp);
            }
            else
            {
                _regenActive = false;
            }
        }

        void OnDrawGizmosSelected() => attackArea.DrawGizmo(transform, Color.red);
    }
}
