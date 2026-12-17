using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Port dari enemy_3.gd (boss di level 5 dan 10), dengan perbaikan bug asli (sama dengan versi web,
    /// modifikasi/enemy_3.gd):
    /// - Boss menyerang berulang (asli: AttackTimer berulang tanpa berhenti, jadi boss hanya menyerang sekali).
    /// - Jarak serang diukur dari tengah badan ke tengah badan (asli: dari titik asal node, ~22 px di kiri
    ///   badan boss, sehingga boss yang datang dari kanan berhenti terlalu jauh dan selalu meleset).
    /// - Statistik per level boss: level 5 HP 120 / damage 8 / defense 3, level 10 HP 180 / 12 / 5
    ///   (asli: damage 5 dan defense 9, sehingga pukulan pemain hanya mengurangi 1 HP).
    /// - Tidak ada animasi idle: boss berdiri dengan pose jalan.
    /// Bar HP-nya ditampilkan BossHpBar di tengah atas layar.
    /// </summary>
    public class BossEnemy : EnemyBase
    {
        public int baseSpeed = 60;
        public float attackRangePx = 45f;
        public float attackCooldown = 1.8f;
        [Tooltip("Detik sejak ayunan dimulai sampai pukulan mendarat.")]
        public float attackWindup = 0.35f;
        // Per tingkat boss (level 5 = tingkat 1 ... level 30 = tingkat 6), sama dengan web.
        public int[] hpByTier = { 120, 170, 220, 270, 320, 370 }; // +50 tiap boss berikutnya
        public int[] damageByTier = { 8, 11, 13, 15, 18, 22 };
        public int[] defenseByTier = { 3, 4, 5, 6, 6, 7 };

        [Header("Terbang (naga)")]
        [Tooltip("Bergantian di darat (groundTime) dan di udara (airTime); dari udara menyemburkan api miring ke bawah.")]
        public bool canFly;
        public float groundTime = 7f, airTime = 8f, flyAltPx = 110f, climbSpeedPx = 140f, flySpeedPx = 90f;
        [Tooltip("Api dari udara mengenai tanah antara fireNearPx dan fireFarPx di depan tengah badan.")]
        public float fireNearPx = 110f, fireFarPx = 300f;
        [Tooltip("Naga melayang sejauh ini di belakang sasaran supaya apinya tepat mengenai.")]
        public float hoverAheadPx = 200f;
        [Header("Bola api (naga)")]
        [Tooltip("Setiap serangan juga menembakkan bola api ke arah pemain (atau depan kandang).")]
        public bool shootsFireball;
        public Sprite[] fireballFrames;
        public Sprite[] explosionFrames;
        public float fireballSpeedPx = 320f, mouthAheadPx = 120f, mouthUpPx = 135f;
        float _groundY, _altPx, _phaseT;
        string _airState = "";
        bool _airAttack;

        public override bool Airborne => _airState != "" || _altPx > 0f;

        public AreaBox attackArea = new AreaBox { centerPx = new Vector2(26.5f, -35.5f), sizePx = new Vector2(75f, 63f) };

        [Tooltip("Pemain sedekat ini (piksel, horizontal) dilawan; selebihnya boss berjalan ke kandang.")]
        public float engageRange = 90f;
        [Tooltip("Jarak tengah badan ke sisi kanan kandang untuk mulai memukul kandang (piksel).")]
        public float baseAttackRange = 30f;

        [Tooltip("Lama animasi serang (detik); setelahnya boss kembali ke pose jalan.")]
        public float attackAnimSeconds = 5f / 6f; // 5 frame pada 6 fps
        [Tooltip("Nama di bar HP boss.")]
        public string bossTitle = "BOSS";

        bool _hitBase;
        int _speed;
        int _damage;
        int _maxHp;
        int _defense;
        int _currentHp;
        float _cooldown;
        float _windup = -1f;
        float _attackAnimLeft;

        public int CurrentHp => _currentHp;
        public int MaxHp => _maxHp;

        void Start()
        {
            var level = GameManager.Instance != null ? GameManager.Instance.DayCount : 5;
            var tier = Mathf.Clamp(level / 5, 1, hpByTier.Length) - 1;
            _speed = ScaledSpeed(baseSpeed);
            // Tingkat kesulitan di Settings (EASY / NORMAL / HARD) mengalikan HP dan serangan.
            _damage = GameSettings.EnemyDamage(damageByTier[tier]);
            _maxHp = GameSettings.EnemyHp(hpByTier[tier]);
            _defense = defenseByTier[tier];
            _currentHp = _maxHp;
            attackArea.Monitoring = true;
            _groundY = transform.position.y;
            Player = FindPlayer();
            BossHpBar.SetTitle(bossTitle);
            BossHpBar.Show(_currentHp, _maxHp);
        }

        void OnDestroy() => BossHpBar.Hide();

        static float BodyX(Component body)
        {
            foreach (var col in body.GetComponents<Collider2D>())
                if (!col.isTrigger)
                    return col.bounds.center.x;
            return body.transform.position.x;
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            _cooldown = Mathf.Max(_cooldown - dt, 0f);
            _attackAnimLeft = Mathf.Max(_attackAnimLeft - dt, 0f);
            if (_windup >= 0f)
            {
                _windup -= dt;
                if (_windup < 0f)
                    LandHit();
            }

            if (canFly)
                IgnorePlayerBody(Airborne || (IgnoringPlayerBody && OverlapsPlayerBody()));
            if (canFly && UpdateFlight(dt))
            {
                attackArea.Step(transform, Body);
                return;
            }
            // Sama dengan prajurit: menuju kandang, melawan pemain yang dekat, memukul kandang bila sampai.
            var farm = FarmBase.Instance;
            var dxPx = Player != null ? (BodyX(Player) - BodyX(this)) * Px.PerUnit : float.PositiveInfinity;
            // Pemain yang jatuh (nyawa habis, sedang menjawab kuis) diabaikan: musuh terus ke kandang.
            if (Player != null && !Player.Downed && Mathf.Abs(dxPx) <= engageRange)
            {
                var moveDir = Mathf.Sign(dxPx);
                var velocity = moveDir * _speed;
                animatedSprite.FlipH = moveDir < 0f;
                if (Mathf.Abs(dxPx) <= attackRangePx)
                {
                    velocity = 0f;
                    AttackPlayer();
                }
                else if (_attackAnimLeft <= 0f)
                {
                    animatedSprite.Play("run");
                }
                MoveHorizontal(velocity);
            }
            else if (farm != null && !farm.Destroyed)
            {
                animatedSprite.FlipH = true;
                if ((BodyX(this) - farm.FrontX) * Px.PerUnit <= baseAttackRange)
                {
                    if (_cooldown <= 0f)
                    {
                        AttackPlayer();
                        _hitBase = true;
                    }
                    else
                    {
                        Stand();
                    }
                }
                else
                {
                    if (_attackAnimLeft <= 0f)
                        animatedSprite.Play("run");
                    MoveHorizontal(-_speed);
                }
            }
            else
            {
                Stand();
            }
            attackArea.Step(transform, Body);
        }

        /// <summary>Naga: true selama di udara (gerakan diurus di sini).</summary>
        bool UpdateFlight(float dt)
        {
            _phaseT += dt;
            if (_airState == "")
            {
                var busy = _windup >= 0f || _attackAnimLeft > 0f;
                if (_phaseT < groundTime || busy)
                    return false;
                _airState = "up";
                _phaseT = 0f;
                animatedSprite.Play("fly");
            }
            var farm = FarmBase.Instance;
            var hasPlayer = Player != null && !Player.Downed;
            var targetX = float.NaN;
            if (hasPlayer)
                targetX = BodyX(Player);
            else if (farm != null && !farm.Destroyed)
                targetX = farm.FrontX;
            var face = animatedSprite.FlipH ? -1f : 1f;
            if (!float.IsNaN(targetX))
            {
                var d = (targetX - BodyX(this)) * Px.PerUnit;
                if (Mathf.Abs(d) > 20f)
                    face = Mathf.Sign(d);
                animatedSprite.FlipH = face < 0f;
            }
            var x = Body.position.x;
            switch (_airState)
            {
                case "up":
                    _altPx = Mathf.Min(_altPx + climbSpeedPx * dt, flyAltPx);
                    if (_altPx >= flyAltPx)
                    {
                        _airState = "fly";
                        _phaseT = 0f;
                    }
                    break;
                case "fly":
                    var attacking = _airAttack || _attackAnimLeft > 0f;
                    if (!float.IsNaN(targetX) && !attacking)
                    {
                        var hoverX = targetX - face * Px.U(hoverAheadPx);
                        var dx = (hoverX - BodyX(this)) * Px.PerUnit;
                        if (Mathf.Abs(dx) > 8f)
                            x += Mathf.Sign(dx) * Px.U(Mathf.Min(flySpeedPx * dt, Mathf.Abs(dx)));
                        if (Mathf.Abs(dx) < 40f && _cooldown <= 0f)
                        {
                            animatedSprite.Play("fly_attack");
                            _airAttack = true;
                            HasHitPlayer = false;
                            _cooldown = attackCooldown + 0.6f;
                            _windup = attackWindup;
                            _attackAnimLeft = attackAnimSeconds;
                        }
                    }
                    if (_phaseT >= airTime && !attacking)
                        _airState = "down";
                    break;
                case "down":
                    _altPx = Mathf.Max(_altPx - climbSpeedPx * dt, 0f);
                    if (_altPx <= 0f)
                    {
                        _airState = "";
                        _phaseT = 0f;
                        animatedSprite.Play("run");
                    }
                    break;
            }
            if (_attackAnimLeft <= 0f && _airState != "")
                animatedSprite.Play("fly");
            Body.MovePosition(new Vector2(x, _groundY + Px.U(_altPx)));
            return Airborne;
        }

        /// <summary>Api dari udara mengenai pemain / kandang yang ada di jalur api di tanah.</summary>
        void AirFireHit()
        {
            PlayAttackSfx();
            var face = animatedSprite.FlipH ? -1f : 1f;
            var cx = BodyX(this);
            var a = cx + face * Px.U(fireNearPx);
            var b = cx + face * Px.U(fireFarPx);
            var lo = Mathf.Min(a, b);
            var hi = Mathf.Max(a, b);
            if (Player != null && !Player.Downed)
            {
                var px = BodyX(Player);
                if (px >= lo && px <= hi)
                {
                    Player.TakeDamage(_damage);
                    HasHitPlayer = true;
                }
            }
            var farm = FarmBase.Instance;
            if (farm != null && !farm.Destroyed && farm.FrontX >= lo && farm.FrontX <= hi)
                farm.TakeDamage(_damage);
        }

        /// <summary>Boss tidak punya animasi idle: berdiri dengan pose jalan.</summary>
        void Stand()
        {
            if (_attackAnimLeft > 0f || animatedSprite == null)
                return;
            animatedSprite.Play("run");
            animatedSprite.Stop();
        }

        void AttackPlayer()
        {
            if (_cooldown > 0f)
            {
                Stand();
                return;
            }
            animatedSprite.Play("attack");
            HasHitPlayer = false;
            _hitBase = false;
            _cooldown = attackCooldown;
            _windup = attackWindup;
            _attackAnimLeft = attackAnimSeconds;
        }

        void ShootFireball()
        {
            PlayAttackSfx();
            var face = animatedSprite.FlipH ? -1f : 1f;
            var feet = float.NaN;
            foreach (var col in GetComponents<Collider2D>())
                if (!col.isTrigger)
                    feet = col.bounds.min.y;
            if (float.IsNaN(feet))
                feet = transform.position.y;
            var ground = feet - Px.U(_altPx);
            var mouth = new Vector2(BodyX(this) + face * Px.U(mouthAheadPx), feet + Px.U(mouthUpPx));
            var target = new Vector2(mouth.x + face * Px.U(260f), ground + Px.U(20f));
            var farm = FarmBase.Instance;
            if (Player != null && !Player.Downed)
            {
                Vector2 pc = Player.transform.position;
                foreach (var col in Player.GetComponents<Collider2D>())
                    if (!col.isTrigger)
                        pc = col.bounds.center;
                if (Mathf.Sign(pc.x - mouth.x) == face || Mathf.Abs(pc.x - mouth.x) * Px.PerUnit < 60f)
                    target = pc;
            }
            else if (farm != null && !farm.Destroyed)
            {
                target = new Vector2(farm.FrontX, ground + Px.U(30f));
            }
            var go = new GameObject("Fireball");
            go.transform.position = mouth;
            var fb = go.AddComponent<Fireball>();
            fb.frames = fireballFrames;
            fb.explosionFrames = explosionFrames;
            fb.velocityPx = (target - mouth).normalized * fireballSpeedPx;
            fb.damage = _damage;
            fb.groundY = ground;
            fb.player = Player;
            fb.sortingOrder = animatedSprite ? animatedSprite.GetComponent<SpriteRenderer>().sortingOrder + 5 : 60;
        }

        /// <summary>MAGIC pemain: HP boss langsung berkurang sebanyak amount (tanpa dikurangi pertahanan).</summary>
        public void TakeMagicDamage(int amount)
        {
            if (_dead)
                return;
            PlayHurtSfx();
            _currentHp -= amount;
            BossHpBar.Show(Mathf.Max(_currentHp, 0), _maxHp);
            if (_currentHp <= 0)
                Die();
        }

        void LandHit()
        {
            if (shootsFireball)
                ShootFireball();
            if (_airAttack)
            {
                _airAttack = false;
                AirFireHit();
                return;
            }
            if (_hitBase)
            {
                _hitBase = false;
                if (FarmBase.Instance != null)
                {
                    PlayAttackSfx();
                    FarmBase.Instance.TakeDamage(_damage);
                }
                return;
            }
            if (HasHitPlayer || Player == null)
                return;
            var playerBody = Player.GetComponent<Rigidbody2D>();
            if (attackArea.OverlappingBodies(transform, Body).Contains(playerBody))
            {
                PlayAttackSfx();
                Player.TakeDamage(_damage);
                HasHitPlayer = true;
            }
        }

        public override void TakeDamage(int amount)
        {
            if (_dead)
                return;
            PlayHurtSfx();
            var finalDamage = Mathf.Max(amount - _defense, 1);
            _currentHp -= finalDamage;
            BossHpBar.Show(Mathf.Max(_currentHp, 0), _maxHp);
            if (_currentHp <= 0)
                Die();
        }

        bool _dead; // Destroy baru berlaku di akhir frame: kena lagi di frame yang sama tidak dihitung dua kali

        void Die()
        {
            _dead = true;
            // Naga yang kalah di udara: koinnya jatuh di tanah supaya bisa diambil.
            DropItem(new Vector3(16f, _altPx, 0f));
            DropItem(new Vector3(-16f, _altPx, 0f));
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddKill();
                GameManager.Instance.AddBossKill();
            }
            Destroy(gameObject);
        }

        void OnDrawGizmosSelected() => attackArea.DrawGizmo(transform, Color.magenta);
    }
}
