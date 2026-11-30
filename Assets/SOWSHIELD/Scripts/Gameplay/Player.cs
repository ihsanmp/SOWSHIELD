using UnityEngine;
using UnityEngine.SceneManagement;

namespace SowShield
{
    /// <summary>
    /// Port dari Player1.tres.gd. Semua angka dalam piksel Godot per detik, dikonversi lewat Px.
    /// Kontrol: A/D atau panah = jalan, W/↑/Space = lompat, J/X/klik kiri = serang (tahan untuk terus menyerang).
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

        public int CurrentHp { get; private set; }

        Rigidbody2D _body;
        ContactFilter2D _floorFilter;
        bool _jumpQueued;
        bool _attackQueued;
        bool _gameOver;
        bool _regenActive;
        float _regenLeft;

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
        }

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
