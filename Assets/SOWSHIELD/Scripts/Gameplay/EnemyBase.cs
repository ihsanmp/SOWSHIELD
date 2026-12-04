using UnityEngine;

namespace SowShield
{
    /// <summary>
    /// Dasar semua musuh (grup "enemy" di game asli). Bergerak secara kinematic dan berhenti
    /// saat menabrak sesuatu, seperti CharacterBody2D.move_and_slide() tanpa gravitasi.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour
    {
        public SpriteAnim animatedSprite;
        public GodotTimer attackTimer;
        public GameObject itemDropPrefab;
        [Tooltip("Gambar diturunkan sekian piksel supaya kaki menapak rumput (musuh tidak punya gravitasi dan muncul di y=580).")]
        public float footOffsetPx;
        [Tooltip("Berbaju zirah (ksatria elite, boss): pukulan berbunyi dentang logam, bukan sayatan.")]
        public bool armored;
        [Tooltip("Monster (goblin, skeleton, mushroom, giant goblin): pukulan pedang memakai suara kena monster.")]
        public bool monster;
        [Tooltip("Suara saat musuh ini memberi damage (Audio/Enemies/<jenis>_serang).")]
        public AudioClip attackClip;
        [Tooltip("Suara saat musuh ini terkena damage (Audio/Enemies/<jenis>_sakit).")]
        public AudioClip hurtClip;

        protected void PlayAttackSfx() => EnemySfx.Attack(attackClip);
        protected void PlayHurtSfx() => EnemySfx.Hurt(hurtClip);

        /// <summary>Semua musuh berjalan 25% lebih lambat dari angka dasarnya (sama dengan web, SPEED_SCALE).</summary>
        public const float SpeedScale = 0.75f;

        /// <summary>Bulatkan .5 ke atas seperti roundi() di Godot.</summary>
        protected static int ScaledSpeed(int baseSpeed) => Mathf.FloorToInt(baseSpeed * SpeedScale + 0.5f);

        protected Rigidbody2D Body;
        protected Player Player;
        protected bool HasHitPlayer;

        static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];
        const float Skin = 0.005f;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Body.bodyType = RigidbodyType2D.Kinematic;
        }

        bool _ignoringPlayer;

        /// <summary>
        /// Monster terbang (dan naga saat terbang / mendarat) dipindah langsung lewat posisi. Kalau badannya menimpa
        /// pemain, tabrakan mendorong pemain masuk ke tanah. Selama itu badan tidak bertabrakan dengan pemain;
        /// serangan tetap memakai area serang. Sama dengan web (Enemy1.gd / enemy_3.gd).
        /// </summary>
        protected void IgnorePlayerBody(bool ignore)
        {
            if (ignore == _ignoringPlayer || Player == null)
                return;
            _ignoringPlayer = ignore;
            foreach (var mine in GetComponents<Collider2D>())
                if (!mine.isTrigger)
                    foreach (var theirs in Player.GetComponents<Collider2D>())
                        if (!theirs.isTrigger)
                            Physics2D.IgnoreCollision(mine, theirs, ignore);
        }

        protected bool IgnoringPlayerBody => _ignoringPlayer;

        /// <summary>Badan (collider non-trigger) bertumpuk mendatar dengan badan pemain.</summary>
        protected bool OverlapsPlayerBody()
        {
            if (Player == null)
                return false;
            Bounds? mine = null, theirs = null;
            foreach (var c in GetComponents<Collider2D>())
                if (!c.isTrigger)
                    mine = c.bounds;
            foreach (var c in Player.GetComponents<Collider2D>())
                if (!c.isTrigger)
                    theirs = c.bounds;
            if (mine == null || theirs == null)
                return false;
            return Mathf.Abs(mine.Value.center.x - theirs.Value.center.x) < mine.Value.extents.x + theirs.Value.extents.x + Px.U(2f);
        }

        protected Player FindPlayer() => GameManager.Instance != null ? GameManager.Instance.player : FindAnyObjectByType<Player>();

        /// <summary>Jarak antar titik asal dalam piksel Godot.</summary>
        protected float DistanceToPlayerPx() =>
            Vector2.Distance(transform.position, Player.transform.position) * Px.PerUnit;

        protected float DirectionToPlayer() => Mathf.Sign(Player.transform.position.x - transform.position.x) *
                                               (Mathf.Approximately(Player.transform.position.x, transform.position.x) ? 0f : 1f);

        /// <summary>Gerak horizontal (piksel/detik), berhenti di depan penghalang.</summary>
        protected void MoveHorizontal(float velocityPx)
        {
            var delta = Px.U(velocityPx) * Time.fixedDeltaTime;
            if (Mathf.Approximately(delta, 0f))
                return;
            var dir = new Vector2(Mathf.Sign(delta), 0f);
            var allowed = Mathf.Abs(delta);
            var filter = new ContactFilter2D { useTriggers = false };
            var count = Body.Cast(dir, filter, Hits, allowed + Skin);
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                if (hit.distance <= 0.0001f)
                {
                    // Sudah tumpang tindih saat muncul (misalnya sesama musuh di titik spawn yang sama): abaikan.
                    if (hit.collider.GetComponentInParent<EnemyBase>() != null)
                        continue;
                    allowed = 0f;
                    break;
                }
                allowed = Mathf.Min(allowed, hit.distance - Skin);
            }
            if (allowed > 0f)
                Body.MovePosition(Body.position + dir * allowed);
        }

        protected void OnAttackAreaBodyEntered(Rigidbody2D body, int damage)
        {
            var player = body.GetComponent<Player>();
            if (player != null && !HasHitPlayer)
            {
                PlayAttackSfx();
                player.TakeDamage(damage);
                HasHitPlayer = true;
            }
        }

        protected void DropItem(Vector3 offsetPx)
        {
            if (itemDropPrefab == null)
                return;
            var item = Instantiate(itemDropPrefab, transform.position + Px.Local(offsetPx.x, offsetPx.y), Quaternion.identity, transform.parent);
            item.name = itemDropPrefab.name;
        }

        /// <summary>Sedang di udara (monster terbang, naga terbang): tidak ikut turun di jembatan.</summary>
        public virtual bool Airborne => false;

        public abstract void TakeDamage(int amount);
    }
}
