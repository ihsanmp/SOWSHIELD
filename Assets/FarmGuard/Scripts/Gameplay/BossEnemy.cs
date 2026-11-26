using UnityEngine;

namespace FarmGuard
{
    /// <summary>
    /// Port dari enemy_3.gd (boss yang muncul setiap hari ke-7).
    /// Perilaku asli dipertahankan apa adanya:
    /// - day_cycle selalu 1, jadi boss_cycle = 0: damage 5, HP 95, defense 9;
    /// - AttackTimer memakai pengaturan bawaan Godot (1 detik, berulang), jadi boss hanya menyerang sekali;
    /// - area serangan aktif sejak muncul, jadi sentuhan pertama dengan pemain langsung melukai.
    /// </summary>
    public class BossEnemy : EnemyBase
    {
        public int baseSpeed = 60;
        public int baseDamage = 15;
        public int baseHp = 100;
        public int baseDefense = 10;
        public int dayCycle = 1;

        public AreaBox attackArea = new AreaBox { centerPx = new Vector2(26.5f, -35.5f), sizePx = new Vector2(75f, 63f) };

        int _speed;
        int _damage;
        int _maxHp;
        int _defense;
        int _currentHp;

        protected override void Awake()
        {
            base.Awake();
            if (attackTimer)
                attackTimer.Timeout += OnAttackTimerTimeout;
            if (animatedSprite)
                animatedSprite.Finished += OnAnimatedSpriteAnimationFinished;
            attackArea.BodyEntered += b => OnAttackAreaBodyEntered(b, _damage);
        }

        void Start()
        {
            var bossCycle = dayCycle / 7;
            _speed = baseSpeed;
            _damage = baseDamage + (bossCycle - 1) * 10;
            _maxHp = baseHp + (bossCycle - 1) * 5;
            _defense = baseDefense + (bossCycle - 1) * 1;
            _currentHp = _maxHp;
            Player = FindPlayer();
        }

        void FixedUpdate()
        {
            if (Player != null)
            {
                var dist = DistanceToPlayerPx();
                if (dist <= 1000f)
                {
                    var moveDir = DirectionToPlayer();
                    var velocity = moveDir * _speed;
                    animatedSprite.FlipH = moveDir < 0f;
                    if (dist <= 60f)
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
                animatedSprite.Play("idle"); // animasi "idle" tidak ada di boss asli; diabaikan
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

        void OnAnimatedSpriteAnimationFinished()
        {
            if (animatedSprite.Animation == "attack")
                animatedSprite.Play("idle");
        }

        public override void TakeDamage(int amount)
        {
            var finalDamage = Mathf.Max(amount - _defense, 1);
            _currentHp -= finalDamage;
            if (_currentHp <= 0)
                Die();
        }

        void Die()
        {
            DropItem(new Vector3(16f, 0f, 0f));
            DropItem(new Vector3(-16f, 0f, 0f));
            if (GameManager.Instance != null)
                GameManager.Instance.AddKill();
            Destroy(gameObject);
        }

        void OnDrawGizmosSelected() => attackArea.DrawGizmo(transform, Color.magenta);
    }
}
