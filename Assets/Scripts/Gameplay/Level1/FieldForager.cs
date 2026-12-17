using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(EnemyHealth), typeof(SpriteRenderer))]
    public sealed class FieldForager : MonoBehaviour
    {
        public const int FarmHealth = 45;
        public const int SummonedHealth = 15;
        private const int BiteDamage = 8;
        [SerializeField] private Vector2 patrolOffset = Vector2.right * 1.5f;
        [SerializeField] private Vector2[] patrolRoute;
        [SerializeField] private Sprite lootSprite;
        [SerializeField] private Sprite idleFrame;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] fallFrames;
        [SerializeField] private Sprite[] biteFrames;
        [SerializeField] private bool summoned;
        private Rigidbody2D body;
        private EnemyHealth health;
        private SpriteRenderer sprite;
        private FieldInventory inventory;
        private PlayerHealth player;
        private PlayerHealthAndScore wellPlayer;
        private GiengLangAdventure wellAdventure;
        private Vector2 home, previousPosition;
        private float deathAt, nextBite, biteStartedAt, biteImpactAt, strideDistance, speed, blockedFor;
        private float respawnAt, hitFreezeUntil;
        private int waypoint, routeDirection = 1;
        private bool returning, hidden;
        private BitePhase bitePhase;
        private enum BitePhase { None, Windup, Recovery }
        private const float PatrolSpeed = 2.15f;
        private const float DistancePerRunFrame = .17f;
        private const float FarmBiteRange = .75f;
        private const float FarmBiteWindup = .32f;
        private const float FarmBiteSnap = .12f;
        private const float FarmBiteRecovery = .28f;
        private const float FarmBiteCooldown = 2f;
        private const float RespawnDelay = 25f;
        private const float RespawnClearance = 3.5f;
        private const float HitStunDuration = .45f;

        private Transform PlayerTransform => player ? player.transform : wellPlayer ? wellPlayer.transform : null;
        private bool PlayerAlive => player ? !player.IsDead : wellPlayer && wellPlayer.currentHP > 0;
        private bool CanAct => Level1Manager.CanPlay && (!wellAdventure || (wellAdventure.IsExploring && !wellAdventure.QuizOpen));

        internal static Sprite DefaultLootSprite { get; private set; }
        internal bool CanRespawn => !summoned;
        internal bool ReadyToRespawn => hidden && Time.time >= respawnAt && CanAct &&
            !GameplayFlow.IsFrozen && PlayerTransform && PlayerAlive &&
            ((Vector2)PlayerTransform.position - home).sqrMagnitude > RespawnClearance * RespawnClearance;

        internal void SetFarmRun(Vector2 start, Vector2 end)
        {
            patrolRoute = new[] { start, end };
            waypoint = 1;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<EnemyHealth>();
            sprite = GetComponent<SpriteRenderer>();
            if (lootSprite) DefaultLootSprite = lootSprite;
            home = previousPosition = body.position;
            health.Died += DropLoot;
            health.Damaged += OnDamaged;
        }

        private void Start()
        {
            inventory = FindAnyObjectByType<FieldInventory>();
            wellAdventure = FindAnyObjectByType<GiengLangAdventure>();
            if (inventory)
            {
                player = inventory.GetComponent<PlayerHealth>();
                wellPlayer = inventory.GetComponent<PlayerHealthAndScore>();
            }
            if (!player && !wellPlayer) wellPlayer = FindAnyObjectByType<PlayerHealthAndScore>();
            if (CanRespawn && player) player.Respawned += ExpediteRespawn;
            if (CanRespawn && wellPlayer) wellPlayer.Died += ExpediteRespawn;
        }
        private void OnDestroy()
        {
            if (health)
            {
                health.Died -= DropLoot;
                health.Damaged -= OnDamaged;
            }
            if (CanRespawn && player) player.Respawned -= ExpediteRespawn;
            if (CanRespawn && wellPlayer) wellPlayer.Died -= ExpediteRespawn;
        }

        private void DamagePlayer(Vector2 toward)
        {
            if (player) player.TakeDamage(BiteDamage, toward);
            else if (wellPlayer) wellPlayer.TakeDamage(BiteDamage, toward, 2f);
        }

        private void OnDamaged()
        {
            hitFreezeUntil = Time.time + HitStunDuration;
            bitePhase = BitePhase.None;
        }

        internal void HideUntilRespawn()
        {
            hidden = true;
            sprite.enabled = false;
            body.simulated = false;
        }

        private void ExpediteRespawn()
        {
            if (health.IsDead) respawnAt = Time.time;
        }

        internal void RespawnAtHome()
        {
            previousPosition = home;
            strideDistance = speed = blockedFor = 0f;
            waypoint = 0;
            routeDirection = 1;
            returning = false;
            bitePhase = BitePhase.None;
            nextBite = 0f;
            hitFreezeUntil = 0f;
            health.ResetForRetry(home);
            if (idleFrame) sprite.sprite = idleFrame;
            sprite.enabled = true;
            body.simulated = true;
            hidden = false;
        }

        private void FixedUpdate()
        {
            if (hidden) return;
            Vector2 position = body.position;
            float distance = Vector2.Distance(position, previousPosition);
            previousPosition = position;
            speed = distance / Time.fixedDeltaTime;
            if (health.IsDead) return;
            if (!CanAct)
            {
                bitePhase = BitePhase.None;
                body.linearVelocity = Vector2.zero;
                return;
            }
            if (Time.time < hitFreezeUntil || health.IsHurt || health.IsStaggered)
            {
                bitePhase = BitePhase.None;
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, 28f * Time.fixedDeltaTime);
                return;
            }
            strideDistance += distance;
            Transform pt = PlayerTransform;
            if (summoned && pt && PlayerAlive && Vector2.Distance(home, pt.position) < 3.5f &&
                CombatSight.IsClear(body.position, pt.position, gameObject, pt.gameObject))
            {
                Vector2 toward = (Vector2)pt.position - body.position;
                if (toward.sqrMagnitude <= .68f * .68f && Time.time >= nextBite)
                {
                    nextBite = Time.time + 1.4f;
                    DamagePlayer(toward);
                }
                Move(toward, 1.65f);
                return;
            }

            if (!summoned && TryFarmBite()) return;

            if (patrolRoute != null && patrolRoute.Length > 1)
            {
                FollowRoute();
                return;
            }

            Vector2 target = returning ? home : home + patrolOffset;
            if ((target - body.position).sqrMagnitude < .0225f)
            {
                returning = !returning;
                target = returning ? home : home + patrolOffset;
            }
            Vector2 delta = target - body.position;
            if (!CombatSight.IsClear(body.position, target, gameObject, gameObject))
            {
                returning = !returning;
                body.linearVelocity = Vector2.zero;
                return;
            }
            Move(delta, summoned ? .95f : PatrolSpeed);
        }

        private bool TryFarmBite()
        {
            if (bitePhase == BitePhase.Recovery)
            {
                if (Time.time < biteImpactAt + FarmBiteRecovery)
                {
                    body.linearVelocity = Vector2.zero;
                    return true;
                }
                bitePhase = BitePhase.None;
            }

            Transform pt = PlayerTransform;
            Vector2 toward = pt ? (Vector2)pt.position - body.position : Vector2.zero;
            if (bitePhase == BitePhase.None)
            {
                if (Time.time < nextBite || !CanBite(toward)) return false;
                bitePhase = BitePhase.Windup;
                biteStartedAt = Time.time;
                nextBite = biteStartedAt + FarmBiteWindup + FarmBiteCooldown;
            }

            // The pose animates in place; patrol motion stays off through the snap and recovery.
            body.linearVelocity = Vector2.zero;
            if (Mathf.Abs(toward.x) > .01f) sprite.flipX = toward.x > 0f;
            if (Time.time >= biteStartedAt + FarmBiteWindup)
            {
                bitePhase = BitePhase.Recovery;
                biteImpactAt = Time.time;
                if (CanBite(toward)) DamagePlayer(toward);
            }
            return true;
        }

        private bool CanBite(Vector2 toward) =>
            PlayerTransform && PlayerAlive && toward.sqrMagnitude <= FarmBiteRange * FarmBiteRange &&
            CombatSight.IsClear(body.position, PlayerTransform.position, gameObject, PlayerTransform.gameObject);

        private Sprite BitePose()
        {
            if (biteFrames == null || biteFrames.Length != 4) return idleFrame;
            if (bitePhase == BitePhase.Windup)
                return biteFrames[Time.time - biteStartedAt < FarmBiteWindup / 2f ? 0 : 1];
            return biteFrames[Time.time - biteImpactAt < FarmBiteSnap ? 2 : 3];
        }

        private void FollowRoute()
        {
            if ((patrolRoute[waypoint] - body.position).sqrMagnitude < .12f * .12f)
            {
                AdvanceWaypoint();
                blockedFor = 0f;
            }

            bool clear = CombatSight.IsClear(body.position, patrolRoute[waypoint], gameObject, gameObject);
            blockedFor = clear && speed > .1f ? 0f : blockedFor + Time.fixedDeltaTime;
            if (blockedFor > .6f)
            {
                routeDirection = -routeDirection;
                AdvanceWaypoint();
                blockedFor = 0f;
                return;
            }
            if (clear) Move(patrolRoute[waypoint] - body.position, PatrolSpeed);
            else body.linearVelocity = Vector2.zero;
        }

        private void AdvanceWaypoint() =>
            waypoint = (waypoint + routeDirection + patrolRoute.Length) % patrolRoute.Length;

        private void Move(Vector2 delta, float speed)
        {
            body.linearVelocity = Vector2.ClampMagnitude(delta * 5f, speed);
            if (Mathf.Abs(delta.x) > .08f) sprite.flipX = delta.x > 0f;
        }

        private void Update()
        {
            if (hidden) return;
            if (health.IsDead)
            {
                if (fallFrames.Length > 0)
                    sprite.sprite = fallFrames[Mathf.Min(Mathf.FloorToInt((Time.time - deathAt) * 8f), fallFrames.Length - 1)];
                return;
            }
            bool stunned = Time.time < hitFreezeUntil || health.IsHurt || health.IsStaggered;
            if (bitePhase != BitePhase.None && !stunned)
                sprite.sprite = BitePose();
            else if (speed > .15f && !stunned && runFrames.Length > 0)
                sprite.sprite = runFrames[Mathf.FloorToInt(strideDistance / DistancePerRunFrame) % runFrames.Length];
            else if (idleFrame) sprite.sprite = idleFrame;
        }

        private void DropLoot()
        {
            deathAt = Time.time;
            respawnAt = deathAt + RespawnDelay;
            if (summoned || !inventory) return;
            FieldLoot.Drop(inventory, body.position, FieldInventory.FarmGold, inventory.RollGearDrop(.45f), lootSprite);
        }
    }
}
