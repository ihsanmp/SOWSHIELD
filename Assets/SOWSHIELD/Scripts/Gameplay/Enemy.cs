using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Port dari Enemy1.gd (prajurit) dan enemy_2.gd (elite). Keduanya identik kecuali angka,
    /// animasi saat diam, dan hitungan elite kill.
    /// Perbaikan (sama dengan versi web): jarak serang diukur dari tengah badan ke tengah badan. Di game asli
    /// diukur dari titik asal node, yang pada prajurit 40 px di kiri badannya, sehingga prajurit yang datang
    /// dari kanan berhenti terlalu jauh dan pukulannya tidak pernah mengenai pemain.
    /// </summary>
    public class Enemy : EnemyBase
    {
        public int speed = 80;
        public float chaseRange = 1000f;
        public float attackRange = 40f; // asli (titik asal ke titik asal); tidak dipakai lagi untuk menyerang
        [Tooltip("Jarak horizontal tengah badan ke tengah badan untuk mulai menyerang (piksel).")]
        public float bodyAttackRange = 45f;
        public int dropChance = 30;

        [Header("Statistik dasar")]
        public int baseHp = 15;
        public int baseDamage = 3;
        [Tooltip("Tambahan HP tiap naik level (prajurit 2, elite 3).")]
        public int hpPerLevel = 2;
        public int baseArmor;

        [Header("Perbedaan prajurit / elite")]
        [Tooltip("Animasi saat tidak mengejar: Enemy1 = idle, Enemy2 = run.")]
        public string patrolAnimation = "idle";
        [Tooltip("Enemy2 dihitung sebagai elite kill.")]
        public bool isElite;

        [Header("Kandang (FarmBase)")]
        [Tooltip("Pemain sedekat ini (piksel, horizontal) dilawan; selebihnya musuh berjalan ke kandang.")]
        public float engageRange = 90f;
        [Tooltip("Jarak tengah badan ke sisi kanan kandang untuk mulai memukul kandang (piksel).")]
        public float baseAttackRange = 30f;
        [Tooltip("Jeda antar pukulan ke kandang (detik), lebih lambat dari ke pemain.")]
        public float baseHitInterval = 1.5f;

        [Header("Monster terbang (ptero)")]
        [Tooltip("Terbang setinggi flyAltPx di atas tanah menuju pemain (bila dekat) atau kandang, lalu menukik untuk " +
                 "menyerang. Panah selalu bisa mengenainya; pedang hanya saat ia menukik atau saat pemain melompat.")]
        public bool flying;
        public float flyAltPx = 80f;
        const float FlyEngage = 200f, DiveDown = 0.42f, DiveUp = 0.6f, DiveCooldown = 1.4f, PlayerAlt = 14f, BaseAlt = 30f;
        float _groundY, _altPx, _diveT = -1f, _diveCd, _diveAlt, _flyTime;
        bool _diveAtPlayer, _diveHit;

        public override bool Airborne => flying;

        public AreaBox attackArea = new AreaBox();
        float _baseCooldown;

        int _maxHp;
        int _currentHp;
        int _damage;
        int _armor;
        EnemyHpBar _hpBar;
        bool _dead; // Destroy baru berlaku di akhir frame: kena lagi di frame yang sama tidak dihitung dua kali

        protected override void Awake()
        {
            base.Awake();
            if (attackTimer)
                attackTimer.Timeout += OnAttackTimerTimeout;
            attackArea.BodyEntered += b => OnAttackAreaBodyEntered(b, _damage);
        }

        void Start()
        {
            speed = ScaledSpeed(speed);
            Player = FindPlayer();
            attackArea.Monitoring = false;
            _groundY = transform.position.y;
            _altPx = flyAltPx;
            // Game asli memanggil main.get_current_day() yang tidak ada, sehingga musuh tidak pernah menguat.
            // Sekarang statistik mengikuti level yang sedang dimainkan (DayCount = level 1-20).
            ScaleStats(GameManager.Instance ? GameManager.Instance.DayCount : 1);
            // Bar HP kecil di atas kepala (EnemyHpBar). Goblin lebih pendek dan sayap ptero menjulang di atas badannya.
            var extraUp = flying ? 8f : name.StartsWith("Goblin") ? -6f : 0f;
            _hpBar = EnemyHpBar.Attach(this, extraUp);
            _hpBar.Set(_currentHp, _maxHp);
        }

        /// <summary>
        /// Musuh berjalan menuju kandang ayam (FarmBase). Pemain yang dekat (engageRange) dilawan dulu; musuh yang
        /// sampai di depan kandang memukul kandang. Di game asli musuh selalu mengejar pemain.
        /// </summary>
        void FixedUpdate()
        {
            _baseCooldown = Mathf.Max(_baseCooldown - Time.fixedDeltaTime, 0f);
            if (flying)
            {
                IgnorePlayerBody(true);
                Fly(Time.fixedDeltaTime);
                return;
            }
            var farm = FarmBase.Instance;
            var dxPx = Player != null ? (BodyX(Player) - BodyX(this)) * Px.PerUnit : float.PositiveInfinity;
            // Pemain yang jatuh (nyawa habis, sedang menjawab kuis) diabaikan: musuh terus ke kandang.
            if (Player != null && !Player.Downed && Mathf.Abs(dxPx) <= engageRange)
            {
                var moveDir = Mathf.Sign(dxPx);
                var velocity = moveDir * speed;
                animatedSprite.FlipH = moveDir < 0f;
                if (Mathf.Abs(dxPx) <= bodyAttackRange)
                {
                    velocity = 0f;
                    AttackPlayer();
                }
                else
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
                    AttackBase(farm);
                }
                else
                {
                    animatedSprite.Play("run");
                    MoveHorizontal(-speed);
                }
            }
            else
            {
                Patrol();
            }
            attackArea.Step(transform, Body);
        }

        /// <summary>Terbang menuju sasaran, menukik saat di atasnya; patukan mendarat bersama frame ke-6 animasi serangan.</summary>
        void Fly(float dt)
        {
            _flyTime += dt;
            _diveCd = Mathf.Max(_diveCd - dt, 0f);
            var farm = FarmBase.Instance;
            var hasPlayer = Player != null && !Player.Downed;
            var dxPlayer = hasPlayer ? (BodyX(Player) - BodyX(this)) * Px.PerUnit : float.PositiveInfinity;
            var chase = hasPlayer && Mathf.Abs(dxPlayer) <= FlyEngage;
            var hasTarget = true;
            float targetX;
            if (chase)
                targetX = BodyX(Player);
            else if (farm != null && !farm.Destroyed)
                targetX = farm.FrontX + Px.U(16f);
            else
            {
                targetX = BodyX(this);
                hasTarget = false;
            }
            var dx = (targetX - BodyX(this)) * Px.PerUnit;
            var x = Body.position.x;
            if (_diveT >= 0f)
            {
                _diveT += dt;
                if (_diveT < DiveDown)
                    _altPx = Mathf.Lerp(flyAltPx, _diveAlt, _diveT / DiveDown);
                else
                {
                    if (!_diveHit)
                    {
                        _diveHit = true;
                        Peck(farm);
                    }
                    var up = Mathf.Clamp01((_diveT - DiveDown) / DiveUp);
                    _altPx = Mathf.Lerp(_diveAlt, flyAltPx, up);
                    if (up >= 1f)
                    {
                        _diveT = -1f;
                        _diveCd = DiveCooldown;
                        animatedSprite.Play("run");
                    }
                }
            }
            else
            {
                animatedSprite.FlipH = dx < 0f;
                if (Mathf.Abs(dx) > 12f)
                {
                    x += Mathf.Sign(dx) * Px.U(Mathf.Min(speed * dt, Mathf.Abs(dx)));
                    animatedSprite.Play("run");
                }
                else if (_diveCd <= 0f && hasTarget)
                {
                    _diveT = 0f;
                    _diveHit = false;
                    _diveAtPlayer = chase;
                    _diveAlt = chase ? PlayerAlt : BaseAlt;
                    animatedSprite.Play("attack");
                }
                else
                {
                    animatedSprite.Play("run");
                }
            }
            var bob = _diveT < 0f ? Mathf.Sin(_flyTime * 4f) * 3f : 0f;
            Body.MovePosition(new Vector2(x, _groundY + Px.U(_altPx + bob)));
        }

        void Peck(FarmBase farm)
        {
            if (_diveAtPlayer)
            {
                if (Player != null && !Player.Downed && Mathf.Abs((BodyX(Player) - BodyX(this)) * Px.PerUnit) <= 34f)
                {
                    PlayAttackSfx();
                    Player.TakeDamage(_damage);
                }
            }
            else if (farm != null && !farm.Destroyed)
            {
                PlayAttackSfx();
                farm.TakeDamage(_damage);
            }
        }

        static float BodyX(Component body)
        {
            foreach (var col in body.GetComponents<Collider2D>())
                if (!col.isTrigger)
                    return col.bounds.center.x;
            return body.transform.position.x;
        }

        void Patrol()
        {
            if (animatedSprite)
                animatedSprite.Play(patrolAnimation);
        }

        void AttackPlayer()
        {
            if (!attackTimer.IsStopped)
                return;
            animatedSprite.Play("attack");
            attackArea.Monitoring = true;
            HasHitPlayer = false;
            attackTimer.StartTimer();
        }

        /// <summary>Pukulan ke kandang langsung mengurangi HP kandang (tidak lewat attackArea, jadi pemain tidak ikut kena).</summary>
        void AttackBase(FarmBase farm)
        {
            if (_baseCooldown > 0f || !attackTimer.IsStopped)
                return;
            _baseCooldown = baseHitInterval;
            animatedSprite.Play("attack");
            attackArea.Monitoring = false;
            HasHitPlayer = true;
            attackTimer.StartTimer();
            PlayAttackSfx();
            farm.TakeDamage(_damage);
        }

        void OnAttackTimerTimeout() => attackArea.Monitoring = false;

        /// <summary>
        /// Makin tinggi level, makin kuat: HP +hpPerLevel per level, serangan +1 tiap 3 level,
        /// armor +1 tiap 4 level (sama dengan versi web).
        /// </summary>
        void ScaleStats(int level)
        {
            var step = Mathf.Max(level - 1, 0);
            // Tingkat kesulitan di Settings (EASY / NORMAL / HARD) mengalikan HP dan serangan.
            _maxHp = GameSettings.EnemyHp(baseHp + step * hpPerLevel);
            _damage = GameSettings.EnemyDamage(baseDamage + step / 3);
            _armor = baseArmor + level / 4;
            _currentHp = _maxHp;
        }

        public override void TakeDamage(int amount)
        {
            if (_dead)
                return;
            PlayHurtSfx();
            var reduced = Mathf.Max(amount - _armor, 1);
            _currentHp -= reduced;
            if (_hpBar)
                _hpBar.Set(Mathf.Max(_currentHp, 0), _maxHp);
            if (_currentHp <= 0)
                Die();
        }

        void Die()
        {
            _dead = true;
            if (itemDropPrefab != null && Random.Range(0, 100) < dropChance)
                DropItem(flying ? new Vector3(0f, _altPx, 0f) : Vector3.zero); // koin monster terbang jatuh ke tanah
            var main = GameManager.Instance;
            if (main != null)
            {
                main.AddKill();
                if (isElite)
                    main.AddEliteKill();
                if (flying)
                    main.AddFlyerKill();
            }
            Destroy(gameObject);
        }

        void OnDrawGizmosSelected() => attackArea.DrawGizmo(transform, Color.yellow);
    }
}
