using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Port dari Enemy1.gd (prajurit) dan enemy_2.gd (elite). Keduanya identik kecuali angka,
    /// animasi saat diam, dan hitungan elite kill.
    /// </summary>
    public class Enemy : EnemyBase
    {
        public int speed = 80;
        public float chaseRange = 1000f;
        public float attackRange = 40f;
        public int dropChance = 30;

        [Header("Statistik dasar")]
        public int baseHp = 15;
        public int baseDamage = 3;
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
            // Game asli memanggil main.get_current_day(), tapi fungsi itu tidak ada di GamePlayScene.gd,
            // jadi statistik selalu dihitung untuk hari 0. Dipertahankan agar perilakunya sama.
            ScaleStats(0);
        }

        void FixedUpdate()
        {
            if (Player != null)
            {
                var dist = DistanceToPlayerPx();
                if (dist <= chaseRange)
                {
                    var moveDir = DirectionToPlayer();
                    var velocity = moveDir * speed;
                    animatedSprite.FlipH = moveDir < 0f;
                    if (dist <= attackRange)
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

        void ScaleStats(int day)
        {
            var growthStage = day / 3;
            _maxHp = baseHp + growthStage * 5;
            _damage = baseDamage + growthStage * 1;
            _armor = baseArmor + growthStage * 1;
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
