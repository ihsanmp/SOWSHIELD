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
        [Tooltip("Tambahan HP tiap naik level (prajurit 4, elite 5).")]
        public int hpPerLevel = 4;
        public int baseArmor;

        [Header("Perbedaan prajurit / elite")]
        [Tooltip("Animasi saat tidak mengejar: Enemy1 = idle, Enemy2 = run.")]
        public string patrolAnimation = "idle";
        [Tooltip("Enemy2 dihitung sebagai elite kill.")]
        public bool isElite;

        public AreaBox attackArea = new AreaBox();

        int _maxHp;
        int _currentHp;
        int _damage;
        int _armor;

        protected override void Awake()
        {
            base.Awake();
            if (attackTimer)
                attackTimer.Timeout += OnAttackTimerTimeout;
            attackArea.BodyEntered += b => OnAttackAreaBodyEntered(b, _damage);
        }

        void Start()
        {
            Player = FindPlayer();
            attackArea.Monitoring = false;
            // Game asli memanggil main.get_current_day() yang tidak ada, sehingga musuh tidak pernah menguat.
            // Sekarang statistik mengikuti level yang sedang dimainkan (DayCount = level 1-10).
            ScaleStats(GameManager.Instance ? GameManager.Instance.DayCount : 1);
        }

        void FixedUpdate()
        {
            if (Player != null)
            {
                var dist = DistanceToPlayerPx();
                var dxPx = (BodyX(Player) - BodyX(this)) * Px.PerUnit;
                if (dist <= chaseRange)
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
                else
                {
                    Patrol();
                }
            }
            else
            {
                Patrol();
            }
            attackArea.Step(transform, Body);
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

        void OnAttackTimerTimeout() => attackArea.Monitoring = false;

        /// <summary>
        /// Makin tinggi level, makin kuat: HP +hpPerLevel per level, serangan +1 tiap 2 level,
        /// armor +1 tiap 3 level (sama dengan versi web).
        /// </summary>
        void ScaleStats(int level)
        {
            var step = Mathf.Max(level - 1, 0);
            // Tingkat kesulitan di Settings (EASY / NORMAL / HARD) mengalikan HP dan serangan.
            _maxHp = GameSettings.EnemyHp(baseHp + step * hpPerLevel);
            _damage = GameSettings.EnemyDamage(baseDamage + step / 2);
            _armor = baseArmor + level / 3;
            _currentHp = _maxHp;
        }

        public override void TakeDamage(int amount)
        {
            var reduced = Mathf.Max(amount - _armor, 1);
            _currentHp -= reduced;
            if (_currentHp <= 0)
                Die();
        }

        void Die()
        {
            if (itemDropPrefab != null && Random.Range(0, 100) < dropChance)
                DropItem(Vector3.zero);
            var main = GameManager.Instance;
            if (main != null)
            {
                main.AddKill();
                if (isElite)
                    main.AddEliteKill();
            }
            Destroy(gameObject);
        }

        void OnDrawGizmosSelected() => attackArea.DrawGizmo(transform, Color.yellow);
    }
}
