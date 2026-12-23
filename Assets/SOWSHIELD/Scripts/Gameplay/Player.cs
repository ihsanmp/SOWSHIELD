using System.Collections.Generic;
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
        public AudioClip boomClip;

        [Header("MAGIC (ulti ledakan, sama dengan web)")]
        [Tooltip("HP boss berkurang sebanyak ini sesuai level magic 1-5; musuh biasa langsung kalah.")]
        public int[] magicBossDamage = { 25, 44, 63, 81, 100 };
        public float magicCooldown = 10f;
        public Sprite[] explosionFrames;
        public TMPro.TMP_Text magicLabel;
        [Tooltip("Kilatan putih layar penuh saat MAGIC dilepas.")]
        public CanvasGroup magicFlash;
        public int MagicLevel { get; private set; }
        float _magicCd;

        public enum Weapon
        {
            Sword,
            Bow
        }

        [Header("Busur (senjata kedua, gambar dari alat/buat_busur.py di proyek web)")]
        public SpriteRenderer bow;
        [Tooltip("Wadah lengan, tangan, busur, dan panah terpasang (ikut diturunkan di jembatan oleh BridgeSag).")]
        public Transform bowRig;
        [Tooltip("Pemain versi memanah tanpa lengan menggantung; menggantikan sprite asli selama busur aktif.")]
        public SpriteRenderer archer;
        [Tooltip("Dua frame napas pemain versi memanah (diputar lebih cepat saat berjalan).")]
        public Sprite[] archerFrames;
        [Tooltip("Lengan yang memegang busur (gambar asli pemain tidak punya pose memegang senjata).")]
        public SpriteRenderer arm;
        [Tooltip("Lengan belakang yang menarik tali busur (di belakang badan, seperti pemanah dilihat dari samping).")]
        public SpriteRenderer armBack;
        [Tooltip("Tangan penarik yang tampil di depan, di tali busur.")]
        public SpriteRenderer drawHand;
        [Tooltip("Panah yang terpasang di busur selama siap ditembak.")]
        public SpriteRenderer nockedArrow;
        [Tooltip("Tali busur ada sekian piksel di belakang genggaman.")]
        public float stringBackPx = 4f;
        public Sprite arrowSprite;
        public TMPro.TMP_Text weaponLabel;
        [Tooltip("Tengah bahu pemain (piksel). Lengan keluar dari bahu sisi depan (ke arah bidikan).")]
        public Vector2 shoulderPx = new Vector2(3.33f, -3f);
        public float shoulderSidePx = 5f;
        [Tooltip("Dari bahu ke tengah tangan, tempat busur dipegang (piksel).")]
        public float armLengthPx = 9.5f;
        [Tooltip("Saat membidik ke atas bahu depan maju sekian piksel (penuh saat lurus ke atas) supaya busur tidak melintang di depan wajah.")]
        public float upShoulderForwardPx = 3f;
        [Tooltip("Saat membidik ke atas lengan memanjang sekian piksel (penuh saat lurus ke atas).")]
        public float upArmExtraPx = 6f;
        public float arrowSpeedPx = 700f;
        public float bowCooldown = 0.55f;
        [Tooltip("Damage panah = atk x angka ini (paling kecil 1).")]
        public float bowDamageScale = 0.6f;

        [Header("Armor dari upgrade Defense (sama dengan web)")]
        [Tooltip("Ketahanan armor per upgrade Defense. Serangan musuh mengurangi armor dulu, baru nyawa.")]
        public int armorPerPoint = 10;
        [Tooltip("Gambar pemain biasa dan pasangan ber-armor-nya, urutan sama (alat/buat_armor.py di proyek web).")]
        public Sprite[] armorFrom;
        public Sprite[] armorTo;
        [Tooltip("Lengan memanah berlengan baju zirah.")]
        public Sprite armArmorSprite;

        public Weapon CurrentWeapon { get; private set; }
        public int ArmorMax { get; private set; }
        public int ArmorNow { get; private set; }
        bool _armorWorn;
        bool _loadedSave;
        Sprite _armNormal;

        public int CurrentHp { get; private set; }

        /// <summary>Nyawa habis: pemain jatuh (tidak bisa bergerak dan tidak bisa diserang) sambil menjawab kuis yang
        /// satu tingkat lebih sulit; game tetap berjalan. Benar: bangkit dengan setengah HP. EXIT: game over.</summary>
        public bool Downed { get; private set; }
        const float ReviveInvuln = 1.5f; // detik kebal setelah bangkit
        const int ReviveTries = 5; // jawaban salah di kuis bangkit sebelum pemain mati
        float _invulnUntil;
        readonly List<(SpriteRenderer renderer, Color color)> _downedTint = new List<(SpriteRenderer, Color)>();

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
        float _archerTime;
        static Texture2D _crosshair;
        bool _crosshairOn;

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f; // gravitasi dihitung manual seperti di Godot
            _floorFilter = new ContactFilter2D { useNormalAngle = true, minNormalAngle = 60f, maxNormalAngle = 120f, useTriggers = false };
        }

        void Start()
        {
            if (!_loadedSave)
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
            _magicCd = Mathf.Max(_magicCd - Time.deltaTime, 0f);
            UpdateMagicLabel();
            // Kontrol baru (lihat GameInput): lompat dengan W/↑/Space/Enter/gamepad,
            // serang dengan J/K/X/klik kiri/gamepad, dan cukup ditahan untuk menyerang terus.
            if (PauseMenu.IsPaused || MathQuiz.BlocksInput || UpgradePanel.BlocksInput || GameManager.GameEnded)
            {
                // Menu, kuis, STATUS, dan layar akhir memakai kursor biasa.
                SetCrosshair(false);
                // Tombol yang ditekan selama jeda tidak dijalankan setelah permainan dilanjutkan.
                _jumpQueued = false;
                _attackQueued = false;
                return;
            }
            SetCrosshair(CurrentWeapon == Weapon.Bow);
            if (GameInput.SwitchWeaponPressed)
                ToggleWeapon();
            if (GameInput.MagicPressed && MagicLevel > 0 && _magicCd <= 0f && !Downed)
                CastMagic();
            if (_castT > 0f)
                UpdateCastPose(Time.deltaTime);
            else if (CurrentWeapon == Weapon.Bow)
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
            if (Downed)
            {
                // Jatuh: diam di tempat (tetap kena gravitasi), tidak bergerak dan tidak menyerang.
                velocity.x = 0f;
                if (!IsOnFloor())
                    velocity.y -= Px.U(gravity) * dt;
                _body.linearVelocity = velocity;
                return;
            }
            HandleMovement(ref velocity, dt);
            HandleJump(ref velocity);
            if (_castT > 0f)
            {
                // Pose MAGIC: tidak menyerang sampai pose selesai.
                _bowCooldownLeft = Mathf.Max(_bowCooldownLeft - dt, 0f);
                _attackQueued = false;
            }
            else if (CurrentWeapon == Weapon.Bow)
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
            var casting = _castT > 0f;
            if (bow)
                bow.enabled = isBow && !casting;
            if (arm)
                arm.enabled = isBow || casting;
            if (armBack)
                armBack.enabled = isBow && !casting;
            if (drawHand)
                drawHand.enabled = isBow && !casting;
            if (archer)
            {
                archer.enabled = isBow || casting;
                var original = sprite ? sprite.GetComponent<SpriteRenderer>() : null;
                if (original)
                    original.enabled = !(isBow || casting);
            }
            if (nockedArrow)
                nockedArrow.enabled = isBow && !casting && _bowCooldownLeft <= 0f;
            if (_glow)
                _glow.enabled = casting;
            if (weaponLabel)
                weaponLabel.text = isBow ? "WEAPON: BOW" : "WEAPON: SWORD"; // tombol ganti senjata ada di HOW TO PLAY
            SetCrosshair(isBow);
        }

        /// <summary>Kursor tanda bidik selama busur aktif; kursor biasa di menu dan saat memakai pedang.</summary>
        void SetCrosshair(bool on)
        {
            if (on == _crosshairOn)
                return;
            _crosshairOn = on;
            if (on)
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

        /// <summary>Bahu sisi depan (ke arah bidikan) atau belakang, relatif terhadap pemain (satuan dunia).</summary>
        Vector2 ShoulderLocal(bool back = false)
        {
            var dir = _aim.x >= 0f ? 1f : -1f;
            if (back)
                return Px.Local(shoulderPx.x - dir * shoulderSidePx, shoulderPx.y);
            // Bahu depan maju sedikit saat membidik ke atas.
            return Px.Local(shoulderPx.x + dir * (shoulderSidePx + upShoulderForwardPx * AimUp()), shoulderPx.y);
        }

        /// <summary>Seberapa ke atas bidikan: 0 (datar atau ke bawah) sampai 1 (lurus ke atas).</summary>
        float AimUp() => Mathf.Clamp01(_aim.y);

        /// <summary>Panjang lengan depan (piksel); memanjang saat membidik ke atas.</summary>
        float ArmLength() => armLengthPx + upArmExtraPx * AimUp();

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
                arm.transform.localScale = new Vector3(ArmLength() / armLengthPx, 1f, 1f); // lengan baju memanjang
            }
            var grip = shoulder + _aim * Px.U(ArmLength());
            var stringPoint = grip - _aim * Px.U(stringBackPx);
            if (bow)
            {
                bow.transform.localPosition = grip;
                bow.transform.localRotation = angle;
            }
            if (armBack)
            {
                // Tangan belakang di tali busur; lengannya mengarah dari bahu belakang ke tali.
                var backDir = (stringPoint - ShoulderLocal(true)).normalized;
                armBack.transform.localPosition = stringPoint - backDir * Px.U(armLengthPx);
                armBack.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(backDir.y, backDir.x) * Mathf.Rad2Deg);
            }
            if (drawHand)
                drawHand.transform.localPosition = stringPoint;
            if (nockedArrow)
            {
                nockedArrow.transform.localPosition = stringPoint + _aim * Px.U(11f);
                nockedArrow.transform.localRotation = angle;
                nockedArrow.enabled = _bowCooldownLeft <= 0f;
            }
            if (sprite)
                sprite.FlipH = _aim.x < 0f;
            if (archer)
            {
                archer.flipX = _aim.x < 0f;
                // Napas pelan saat diam, goyang lebih cepat saat berjalan (sama dengan web).
                _archerTime += Time.deltaTime * (GameInput.Move != 0f ? 4f : 1f);
                if (archerFrames != null && archerFrames.Length > 0)
                    archer.sprite = archerFrames[(int)(_archerTime * 2f) % archerFrames.Length];
            }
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
            go.transform.position = BowOrigin() + _aim * Px.U(ArmLength() + 6f);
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
            if (Downed || Time.time < _invulnUntil)
                return;
            var reduction = 1f - armor * 0.05f;
            if (reduction < 0.5f)
                reduction = 0.5f;
            var reduced = (int)(amount * reduction);
            if (reduced < 1)
                reduced = 1;
            if (ArmorNow > 0)
            {
                // Armor menahan serangan lebih dulu; sisanya (bila armor habis) mengenai nyawa.
                var absorbed = Mathf.Min(ArmorNow, reduced);
                ArmorNow -= absorbed;
                reduced -= absorbed;
                UpdateArmorLook();
                ShowArmor();
                if (reduced <= 0)
                {
                    PlaySfx(hitClip, 0.63f);
                    Debug.Log($"Armor menahan serangan: -{absorbed} (sisa {ArmorNow}/{ArmorMax})");
                    return;
                }
            }
            CurrentHp -= reduced;
            HpLostTotal += reduced;
            if (hpBar)
                hpBar.SetHp(CurrentHp);
            PlaySfx(hurtClip, 0.7f);
            Debug.Log("Player kena serang: -" + reduced);
            if (CurrentHp <= 0)
                FallDown();
        }

        void FallDown()
        {
            CurrentHp = 0;
            if (hpBar)
                hpBar.SetHp(CurrentHp);
            var quiz = GameManager.Instance != null ? GameManager.Instance.quiz : null;
            if (quiz == null || MathQuiz.IsOpen)
            {
                GameOver();
                return;
            }
            Downed = true;
            _attackQueued = false;
            EndCastPose();
            attackArea.Monitoring = false;
            if (sprite)
                sprite.Play("idle");
            // Pemain tampak pudar selama jatuh.
            _downedTint.Clear();
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            {
                _downedTint.Add((r, r.color));
                r.color = r.color * new Color(0.6f, 0.6f, 0.6f, 0.55f);
            }
            Debug.Log("Pemain jatuh: kuis bangkit (game tetap berjalan)");
            // Salah ReviveTries kali: pemain mati, lalu CONTINUE di layar Game Over mengulang hari yang sama (MathQuiz).
            quiz.Ask("YOU FELL!", "Answer correctly to get back up with half your HP.\n" +
                $"{ReviveTries} wrong answers and you die. The game keeps running!",
                false, Revive, false, 1, "Press R, quick!", ReviveTries);
        }

        /// <summary>Jumlah nyawa yang hilang sejak game dimulai (achievement "Untouchable", GameManager).</summary>
        public int HpLostTotal { get; private set; }

        void Revive()
        {
            if (!Downed)
                return;
            Downed = false;
            CurrentHp = Mathf.CeilToInt(maxHp / 2f / 5f) * 5;
            _invulnUntil = Time.time + ReviveInvuln;
            foreach (var (r, c) in _downedTint)
                if (r)
                    r.color = c;
            _downedTint.Clear();
            if (hpBar)
                hpBar.SetHp(CurrentHp);
            Achievements.Add(Achievements.Stat.Revives);
            Debug.Log($"Pemain bangkit: HP {CurrentHp}/{maxHp}");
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
                    // Tiap upgrade Defense: armor makin kuat, dan tambahannya langsung terisi.
                    ArmorMax += armorPerPoint;
                    ArmorNow = Mathf.Min(ArmorNow + armorPerPoint, ArmorMax);
                    UpdateArmorLook();
                    ShowArmor();
                    break;
            }
        }

        public void SetMagicLevel(int level)
        {
            MagicLevel = Mathf.Clamp(level, 0, magicBossDamage.Length);
            UpdateMagicLabel();
        }

        string _magicText;

        void UpdateMagicLabel()
        {
            if (!magicLabel)
                return;
            magicLabel.enabled = MagicLevel > 0;
            if (MagicLevel <= 0)
                return;
            var ready = _magicCd <= 0f;
            var text = ready ? $"MAGIC Lv{MagicLevel}: READY  (Q / Y)" : $"MAGIC Lv{MagicLevel}: {_magicCd:0.0}s";
            if (text == _magicText)
                return;
            _magicText = text;
            magicLabel.text = text;
            magicLabel.color = ready ? new Color32(0xd9, 0xa0, 0xff, 0xff) : new Color32(0x8a, 0x7a, 0x99, 0xff);
        }

        /// <summary>
        /// Ledakan masif: semua musuh biasa langsung kalah, HP boss berkurang magicBossDamage sesuai level magic.
        /// Ledakan raksasa di posisi pemain, ledakan kecil di seluruh layar, kilatan putih, dan layar bergetar.
        /// </summary>
        public void CastMagic()
        {
            _magicCd = magicCooldown;
            Achievements.Add(Achievements.Stat.Magic);
            StartCastPose();
            var bossDamage = magicBossDamage[Mathf.Clamp(MagicLevel, 1, magicBossDamage.Length) - 1];
            PlaySfx(boomClip, 1f);
            var order = sprite ? sprite.GetComponent<SpriteRenderer>().sortingOrder + 30 : 80;
            SpriteBurst.Spawn(explosionFrames, transform.position + (Vector3)Px.Local(0f, -30f), 7f, 13f, 0f, order);
            for (var i = 0; i < 7; i++)
            {
                var p = new Vector3(Px.U(Random.Range(140f, 1080f) - Px.ScreenW / 2f), Px.U(Px.ScreenH / 2f - Random.Range(430f, 560f)), 0f);
                SpriteBurst.Spawn(explosionFrames, p, Random.Range(2.2f, 3.4f), 13f, Random.Range(0.05f, 0.35f), order);
            }
            if (magicFlash)
                StartCoroutine(FlashScreen());
            StartCoroutine(ShakeCamera());
            foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            {
                if (e is BossEnemy boss)
                    boss.TakeMagicDamage(bossDamage);
                else
                    e.TakeDamage(999999);
            }
            Debug.Log($"MAGIC Lv{MagicLevel}: damage boss {bossDamage}");
        }

        System.Collections.IEnumerator FlashScreen()
        {
            magicFlash.transform.SetAsLastSibling();
            // Waktu nyata: kilatan tetap hilang walau game langsung dijeda / menang (Time.timeScale 0).
            for (var t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                magicFlash.alpha = 0.85f * (1f - t / 0.5f);
                yield return null;
            }
            magicFlash.alpha = 0f;
        }

        System.Collections.IEnumerator ShakeCamera()
        {
            var cam = Camera.main;
            if (cam == null)
                yield break;
            var start = cam.transform.position;
            for (var i = 0; i < 8; i++)
            {
                cam.transform.position = start + new Vector3(Px.U(Random.Range(-9f, 9f)), Px.U(Random.Range(-7f, 7f)), 0f);
                yield return new WaitForSecondsRealtime(0.04f);
            }
            cam.transform.position = start;
        }

        /// <summary>Muat progres tersimpan (SaveGame): status, HP, dan armor (penuh, seperti di awal level).</summary>
        // ------------------------------------------------------------------ pose MAGIC

        /// <summary>
        /// Pose melancarkan MAGIC: satu tangan dijulurkan ke depan dengan cahaya sihir di telapaknya (badan tanpa lengan
        /// "archer" + lengan "arm", sama dengan rig busur). Selama pose ini pemain tidak menyerang; setelah selesai pemain
        /// otomatis kembali memegang senjata yang terakhir dipakai (pedang atau busur). Sama dengan web (Player1.tres.gd).
        /// </summary>
        const float CastPoseTime = 0.65f;
        const float CastRaiseTime = 0.1f;
        /// <summary>Lengan sedikit menghadap ke atas (radian, 0 = lurus ke depan; positif = ke bawah seperti Godot).</summary>
        const float CastAngle = -0.12f;
        float _castT;
        float _castDir = 1f;
        SpriteRenderer _glow;
        static Sprite _glowSprite;

        /// <summary>Sedang berpose melancarkan MAGIC.</summary>
        public bool Casting => _castT > 0f;

        void StartCastPose()
        {
            if (archer == null || arm == null)
                return;
            if (sprite && sprite.Animation == "attack")
            {
                attackArea.Monitoring = false;
                sprite.Play("idle");
            }
            _castDir = CurrentWeapon == Weapon.Bow ? (_aim.x < 0f ? -1f : 1f) : (sprite && sprite.FlipH ? -1f : 1f);
            _castT = CastPoseTime;
            if (_glow == null)
            {
                var go = new GameObject("MagicGlow");
                go.transform.SetParent(arm.transform.parent, false);
                _glow = go.AddComponent<SpriteRenderer>();
                _glow.sprite = GlowSprite();
                _glow.sharedMaterial = arm.sharedMaterial;
                _glow.sortingLayerID = arm.sortingLayerID;
                _glow.sortingOrder = arm.sortingOrder + 4;
            }
            UpdateWeaponUI();
            UpdateCastPose(0f);
        }

        void EndCastPose()
        {
            if (_castT <= 0f)
                return;
            _castT = 0f;
            UpdateWeaponUI();
        }

        void UpdateCastPose(float dt)
        {
            _castT = Mathf.Max(_castT - dt, 0f);
            if (_castT <= 0f)
            {
                UpdateWeaponUI(); // kembali memegang senjata terakhir
                return;
            }
            var elapsed = CastPoseTime - _castT;
            var raise = Mathf.Clamp01(elapsed / CastRaiseTime);
            // Lengan berayun dari menggantung (hampir lurus ke bawah) ke depan.
            var a = Mathf.Lerp(1.35f, CastAngle, 1f - (1f - raise) * (1f - raise));
            var dir = new Vector2(_castDir * Mathf.Cos(a), -Mathf.Sin(a));
            Vector2 shoulder = Px.Local(shoulderPx.x + _castDir * shoulderSidePx, shoulderPx.y);
            if (sprite)
                sprite.FlipH = _castDir < 0f;
            if (archer)
            {
                archer.flipX = _castDir < 0f;
                _archerTime += dt;
                if (archerFrames != null && archerFrames.Length > 0)
                    archer.sprite = archerFrames[(int)(_archerTime * 2f) % archerFrames.Length];
            }
            arm.transform.localPosition = shoulder;
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            arm.transform.localScale = Vector3.one;
            if (_glow)
            {
                var pulse = 1f + 0.18f * Mathf.Sin(elapsed * 40f);
                _glow.transform.localPosition = (Vector3)(shoulder + dir * Px.U(armLengthPx + 2.5f));
                _glow.transform.localScale = Vector3.one * (raise * pulse);
                // Memudar di 0,15 detik terakhir.
                _glow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_castT / 0.15f));
            }
        }

        /// <summary>Cahaya sihir 15x15: inti putih, pinggir ungu (sama dengan warna tulisan MAGIC).</summary>
        static Sprite GlowSprite()
        {
            if (_glowSprite)
                return _glowSprite;
            const int size = 15;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var c = (size - 1) / 2f;
            var purple = new Color32(0xb0, 0x6b, 0xff, 0xff);
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = new Vector2(x - c, y - c).magnitude / c;
                if (d > 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                var col = Color.Lerp(new Color(1f, 0.95f, 1f), purple, Mathf.Clamp01(d * 1.6f));
                col.a = Mathf.Clamp01((1f - d) * 1.2f);
                tex.SetPixel(x, y, col);
            }
            tex.Apply();
            _glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), Px.PerUnit);
            return _glowSprite;
        }

        public void LoadSaved(SaveData s)
        {
            _loadedSave = true;
            atk = s.atk;
            maxHp = Mathf.Max(s.maxHp, 1);
            armor = s.armor;
            CurrentHp = Mathf.Clamp(s.hp, 1, maxHp);
            ArmorMax = s.armorPoints * armorPerPoint;
            ArmorNow = ArmorMax;
            if (hpBar)
            {
                hpBar.SetMaxHp(maxHp);
                hpBar.SetHp(CurrentHp);
            }
            UpdateArmorLook();
            ShowArmor();
        }

        /// <summary>Dipanggil GameManager saat lanjut ke level berikutnya: armor penuh lagi.</summary>
        public void RefillArmor()
        {
            ArmorNow = ArmorMax;
            UpdateArmorLook();
            ShowArmor();
        }

        void ShowArmor()
        {
            if (hpBar)
                hpBar.SetArmor(ArmorNow, ArmorMax);
        }

        /// <summary>Baju zirah tampil selama armor masih ada (gambar diganti per frame, animasi tidak terputus).</summary>
        void UpdateArmorLook()
        {
            var worn = ArmorNow > 0;
            if (worn == _armorWorn)
                return;
            _armorWorn = worn;
            if (armorFrom == null || armorTo == null)
                return;
            var map = new Dictionary<Sprite, Sprite>();
            for (var i = 0; i < Mathf.Min(armorFrom.Length, armorTo.Length); i++)
            {
                var from = worn ? armorFrom[i] : armorTo[i];
                var to = worn ? armorTo[i] : armorFrom[i];
                if (from && to)
                    map[from] = to;
            }
            if (sprite)
                sprite.SwapSprites(map);
            if (archerFrames != null)
                for (var i = 0; i < archerFrames.Length; i++)
                    if (archerFrames[i] && map.TryGetValue(archerFrames[i], out var s))
                        archerFrames[i] = s;
            if (archer && archer.sprite && map.TryGetValue(archer.sprite, out var current))
                archer.sprite = current;
            if (armArmorSprite && arm)
            {
                if (!_armNormal)
                    _armNormal = arm.sprite;
                var armSprite = worn ? armArmorSprite : _armNormal;
                arm.sprite = armSprite;
                if (armBack)
                    armBack.sprite = armSprite;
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
