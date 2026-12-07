using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(Rigidbody2D))]
    public sealed class WaterSpiritGuard : MonoBehaviour
    {
        [SerializeField] private GiengLangAdventure adventure;
        [SerializeField] private DinhLangEncounter courtyard;
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealthAndScore playerStats;
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] private Sprite windupSprite;
        [SerializeField] private Sprite movementSprite;
        [SerializeField] private Sprite hurtSprite;
        [SerializeField] private Sprite defeatedSprite;
        [SerializeField] private SpriteRenderer attackWarning;
        [SerializeField] private SpriteRenderer waterBolt;
        [SerializeField, Min(.5f)] private float patrolRadius = 3f;
        [SerializeField, Min(.1f)] private float moveSpeed = 1.7f;

        private const float AttackRange = 3.2f;
        private const float WindupSeconds = .72f;
        private const float BoltSpeed = 6.8f;
        private const float BoltRadius = .2f;
        private const float BoltRange = 4.1f;
        private Rigidbody2D body;
        private EnemyHealth health;
        private Sprite idleSprite;
        private Vector2 origin;
        private Vector2 aim;
        private Vector2 boltDirection;
        private float strikeAt;
        private float readyAt;
        private float castingUntil;
        private float boltDistanceRemaining;
        private float defeatedAt;
        private bool engaged;
        [SerializeField, Min(0)] private float initialAttackDelay;
        public void ResetForRetry()
        {
            CancelWindup(); waterBolt.enabled = false;
            sprite.sprite = idleSprite; sprite.color = Color.white;
            readyAt = Time.time + initialAttackDelay;
            strikeAt = castingUntil = boltDistanceRemaining = 0;
            engaged = false;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<EnemyHealth>();
            health.Died += OnDefeated;
            idleSprite = sprite.sprite;
            origin = body.position;
            readyAt = Time.time + initialAttackDelay;
            if (courtyard)
            {
                attackWarning.transform.SetParent(transform.parent, true);
                waterBolt.transform.SetParent(transform.parent, true);
            }
        }

        private void OnDestroy()
        {
            if (health) health.Died -= OnDefeated;
            if (attackWarning) Destroy(attackWarning.gameObject);
            if (waterBolt) Destroy(waterBolt.gameObject);
        }

        private void OnDisable()
        {
            if (attackWarning) CancelWindup();
            if (waterBolt) waterBolt.enabled = false;
        }

        private void FixedUpdate()
        {
            if (health.IsDead)
            {
                float fade = Mathf.InverseLerp(.26f, 1.1f, Time.time - defeatedAt);
                if (fade > 0f) sprite.color = new Color(1f, 1f, 1f, 1f - fade);
                return;
            }
            if (courtyard ? !courtyard.GuardsCanAttack : !adventure.IsExploring || adventure.QuizOpen)
            {
                CancelWindup();
                waterBolt.enabled = false;
                body.linearVelocity = Vector2.zero;
                sprite.sprite = idleSprite;
                return;
            }
            if (waterBolt.enabled) AdvanceBolt();
            if (health.IsHurt)
            {
                CancelWindup();
                castingUntil = 0f;
                sprite.sprite = hurtSprite ? hurtSprite : idleSprite;
                return;
            }
            if (attackWarning.enabled)
            {
                if (Time.time >= strikeAt) Fire();
                return;
            }
            if (Time.time < castingUntil) return;
            Vector2 target = player.transform.position;
            bool seesPlayer = (courtyard || Vector2.Distance(origin, target) <= patrolRadius + 1f) &&
                CombatSight.IsClear(body.position, target, gameObject, player.gameObject);
            Vector2 delta = target - body.position;
            if (seesPlayer && delta.sqrMagnitude <= AttackRange * AttackRange && !engaged)
            { engaged = true; readyAt = Time.time + initialAttackDelay; }
            if (seesPlayer && delta.sqrMagnitude <= AttackRange * AttackRange && Time.time >= readyAt)
            {
                BeginWindup(target);
                return;
            }
            Vector2 destination = courtyard ? (seesPlayer ? target : courtyard.RouteViaBridge(body.position, target)) : seesPlayer
                ? origin + Vector2.ClampMagnitude(target - origin, patrolRadius)
                : origin + Vector2.right * (Mathf.Sin(Time.time * .85f) * .7f);
            Vector2 step = destination - body.position;
            if (seesPlayer && delta.sqrMagnitude <= 1.5f * 1.5f) step = Vector2.zero;
            sprite.flipX = Mathf.Abs(step.x) > .07f ? step.x < 0f : sprite.flipX;
            body.linearVelocity = Vector2.ClampMagnitude(step * 4f, moveSpeed);
            sprite.sprite = movementSprite && body.linearVelocity.sqrMagnitude > .16f &&
                Mathf.FloorToInt(Time.time * 7f) % 2 == 0 ? movementSprite : idleSprite;
        }

        private void BeginWindup(Vector2 target)
        {
            health.Group?.Begin();
            body.linearVelocity = Vector2.zero;
            aim = target;
            Face(target - body.position);
            strikeAt = Time.time + WindupSeconds;
            CombatFeedback.Warning();
            attackWarning.transform.position = aim;
            attackWarning.enabled = true;
            if (movementSprite) sprite.sprite = movementSprite;
        }

        private void Fire()
        {
            CancelWindup();
            readyAt = Time.time + 1.8f;
            castingUntil = Time.time + .26f;
            if (windupSprite) sprite.sprite = windupSprite;
            boltDirection = (aim - body.position).normalized;
            if (boltDirection.sqrMagnitude <= .01f) boltDirection = sprite.flipX ? Vector2.left : Vector2.right;
            Vector2 start = body.position;
            waterBolt.transform.position = start;
            waterBolt.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(boltDirection.y, boltDirection.x) * Mathf.Rad2Deg);
            boltDistanceRemaining = BoltRange;
            waterBolt.enabled = true;
        }

        private void AdvanceBolt()
        {
            float distance = Mathf.Min(BoltSpeed * Time.fixedDeltaTime, boltDistanceRemaining);
            Vector2 start = waterBolt.transform.position;
            var blockage = FindBoltImpact(start, distance);
            if (blockage)
            {
                waterBolt.enabled = false;
                if (blockage.GetComponentInParent<PlayerController>() == player)
                    playerStats.TakeDamage(18, boltDirection, 2.5f);
                return;
            }
            waterBolt.transform.position = start + boltDirection * distance;
            boltDistanceRemaining -= distance;
            if (boltDistanceRemaining <= 0f) waterBolt.enabled = false;
        }

        private Collider2D FindBoltImpact(Vector2 start, float distance)
        {
            Collider2D closest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var hit in Physics2D.CircleCastAll(start, BoltRadius, boltDirection, distance))
            {
                var collider = hit.collider;
                if (collider.isTrigger || collider.attachedRigidbody == body || hit.distance >= nearestDistance) continue;
                if (courtyard ? collider.GetComponentInParent<EnemyHealth>() != null : collider.GetComponentInParent<WaterSpiritGuard>() != null)
                    continue;
                closest = collider;
                nearestDistance = hit.distance;
            }
            return closest;
        }

        private void Face(Vector2 direction)
        {
            if (Mathf.Abs(direction.x) > .05f) sprite.flipX = direction.x < 0f;
        }

        private void CancelWindup()
        {
            if (!attackWarning.enabled) return;
            attackWarning.enabled = false;
        }

        private void OnDefeated()
        {
            CancelWindup();
            waterBolt.enabled = false;
            defeatedAt = Time.time;
            if (defeatedSprite) sprite.sprite = defeatedSprite;
            if (!health.Group) playerStats.AddScore(10);
        }
    }
}
