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
        [SerializeField, Min(.5f)] private float patrolRadius = 5.5f;
        [SerializeField, Min(.1f)] private float moveSpeed = 1.85f;
        [SerializeField] private Vector2[] patrolRoute;
        [SerializeField, Min(5f)] private float respawnDelay = 40f;

        private enum Skill { Shot, Spray, Ice }
        private Skill skill;
        private Skill[] pattern;
        private int power = 18;
        private float recovery = .93f;
        private float jetSpeed = 8.8f;
        public enum VillageRegion { Bamboo, Courtyard, Lotus }
        [SerializeField] private VillageRegion region;
        internal VillageRegion Region => region;

        private void Start()
        {
            if (courtyard)
            {
                // The lotus patrol and the two altar sentries open with different casts.
                pattern = name.Contains("Tây") || name.EndsWith("10")
                    ? new[] { Skill.Spray, Skill.Shot, Skill.Ice }
                    : new[] { Skill.Ice, Skill.Shot, Skill.Spray };
                health.SetSpiritHealth(ScarecrowPatrol.FieldMaxHealth);
                return;
            }
            if (!Village) return;
            // Mix specialists with stronger mixed casts around the outer pedestals.
            const Skill shot = Skill.Shot, fanShot = Skill.Spray, ice = Skill.Ice;
            switch (name)
            {
                case "WaterSpirit_West": SetStyle(2.05f, .85f, shot, shot, fanShot); break;
                case "WaterSpirit_Lantern": SetStyle(1.78f, .88f, ice, fanShot, shot); break;
                case "WaterSpirit_Bridge": SetStyle(2.18f, .82f, shot, ice); break;
                case "WaterSpirit_Grove": SetStyle(1.95f, .86f, fanShot, shot); break;
                case "WaterSpirit_East": SetStyle(1.91f, .84f, ice, shot, shot); break;
                case "WaterSpirit_CrossfireLeft": SetStyle(2.12f, .79f, fanShot, fanShot, shot); break;
                case "WaterSpirit_Lotus": SetStyle(1.87f, .85f, ice, fanShot, ice, shot); break;
                case "WaterSpirit_SouthEast": SetStyle(2.35f, .76f, shot, fanShot, shot); break;
                case "WaterSpirit_Well": SetStyle(2.26f, .77f, shot, shot, ice); break;
                case "WaterSpirit_CrossfireRight": SetStyle(2.03f, .81f, fanShot, ice, shot); break;
                case "WaterSpirit_Court": SetStyle(2.14f, .8f, ice, shot, fanShot); break;
                default: SetStyle(1.98f, .78f, fanShot, ice, fanShot, shot); break;
            }
        }

        private void SetStyle(float speed, float cooldown, params Skill[] skills)
        {
            health.SetSpiritHealth(ScarecrowPatrol.FieldMaxHealth);
            power = ScarecrowPatrol.FieldClawDamage;
            moveSpeed = speed;
            recovery = cooldown;
            jetSpeed = 8f + speed * .85f;
            pattern = skills;
            sprite.color = Color.white;
        }

        private void LateUpdate()
        {
            if (Village && !health.IsDead && !health.IsHurt) sprite.color = Color.white;
        }
        private int sequence;
        private float side = 1f, switchAt, patrolDeadline;
        private readonly SpriteRenderer[] fan = new SpriteRenderer[2];
        private readonly Vector2[] fanDirections = new Vector2[2];
        private Color boltColor;
        internal bool Village => adventure && !courtyard;
        private float AttackRange => Village ? 5.8f : 3.2f;

        private void ClearShots()
        {
            if (waterBolt) waterBolt.enabled = false;
            foreach (var jet in fan) if (jet) jet.enabled = false;
        }

        private const float WindupSeconds = .72f;
        private const float BoltSpeed = 6.8f;
        private const float BoltRadius = .2f;
        private const float BoltRange = 4.1f;
        private const float RespawnClearance = 4.5f;
        private static readonly Vector2[] CardinalDirs = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        private Rigidbody2D body;
        private EnemyHealth health;
        private Sprite idleSprite;
        private Vector2 origin;
        private Vector2 aim;
        private Vector2 boltDirection;
        private Vector2 roamTarget;
        private float strikeAt;
        private float readyAt;
        private float castingUntil;
        private float boltDistanceRemaining;
        private float defeatedAt;
        private float respawnAt;
        private float nextRoamPickAt;
        private int routeIndex;
        private bool engaged, hidden;
        private Vector3 spriteBaseLocalPos;
        [SerializeField, Min(0)] private float initialAttackDelay;

        internal bool CanRespawn => !courtyard;
        internal bool ReadyToRespawn => hidden && Time.time >= respawnAt &&
            (!adventure || adventure.IsExploring) && !GameplayFlow.IsFrozen &&
            player && (!playerStats || playerStats.currentHP > 0) &&
            ((Vector2)player.transform.position - origin).sqrMagnitude > RespawnClearance * RespawnClearance;

        public void ResetForRetry()
        {
            CancelWindup(); ClearShots();
            sprite.sprite = idleSprite; sprite.color = Color.white;
            if (sprite.transform != transform) sprite.transform.localPosition = spriteBaseLocalPos;
            sprite.transform.localRotation = Quaternion.identity;
            readyAt = Time.time + initialAttackDelay;
            strikeAt = castingUntil = boltDistanceRemaining = 0;
            engaged = false;
            roamTarget = origin;
            nextRoamPickAt = Time.time + .4f;
        }

        internal void HideUntilRespawn()
        {
            hidden = true;
            CancelWindup();
            ClearShots();
            if (sprite) sprite.enabled = false;
            if (body) body.simulated = false;
        }

        internal void RespawnAtOrigin()
        {
            health.ResetForRetry(origin);
            if (sprite) sprite.enabled = true;
            if (body) body.simulated = true;
            hidden = false;
        }

        internal void ExpediteRespawn()
        {
            if (CanRespawn && health.IsDead) respawnAt = Time.time;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<EnemyHealth>();
            health.Died += OnDefeated;
            idleSprite = sprite.sprite;
            // Several village guards reference the same scene renderers. Never share cast state.
            if (Village && attackWarning.name != name + "_Warning")
            {
                attackWarning = Instantiate(attackWarning, transform.parent);
                waterBolt = Instantiate(waterBolt, transform.parent);
                attackWarning.enabled = waterBolt.enabled = false;
            }
            boltColor = waterBolt.color;
            side = body.position.x % 2 < 1 ? 1 : -1;
            spriteBaseLocalPos = sprite.transform.localPosition;
            origin = roamTarget = body.position;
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
            foreach (var jet in fan) if (jet) Destroy(jet.gameObject);
        }

        private void OnDisable()
        {
            if (attackWarning) CancelWindup();
            ClearShots();
        }

        private void FixedUpdate()
        {
            if (hidden) return;
            if (health.IsDead)
            {
                float fade = Mathf.InverseLerp(.26f, 1.1f, Time.time - defeatedAt);
                if (fade > 0f) sprite.color = new Color(1f, 1f, 1f, 1f - fade);
                return;
            }
            if (courtyard ? !courtyard.GuardsCanAttack : (adventure && (!adventure.IsExploring || adventure.QuizOpen)))
            {
                CancelWindup();
                ClearShots();
                body.linearVelocity = Vector2.zero;
                sprite.sprite = idleSprite;
                return;
            }
            if (waterBolt.enabled || (fan[0] && (fan[0].enabled || fan[1].enabled))) AdvanceBolt();
            if (health.IsHurt || health.IsStaggered)
            {
                CancelWindup();
                castingUntil = 0f;
                if (!health.ApplyRecoil()) body.linearVelocity = Vector2.zero;
                sprite.sprite = hurtSprite ? hurtSprite : idleSprite;
                return;
            }
            if (attackWarning.enabled)
            {
                if (Time.time >= strikeAt) Fire();
                return;
            }
            if (Time.time < castingUntil) return;
            if (!player) return;
            Vector2 target = player.transform.position;
            bool seesPlayer = ((courtyard && !courtyard.IsVillageJourney) || Vector2.Distance(origin, target) <= patrolRadius + 2.5f) &&
                CombatSight.IsClear(body.position, target, gameObject, player.gameObject);
            Vector2 delta = target - body.position;
            if (Village && !engaged && delta.sqrMagnitude > 4.7f * 4.7f && Time.timeSinceLevelLoad < 3f)
                seesPlayer = false;
            if (seesPlayer && delta.sqrMagnitude <= AttackRange * AttackRange && !engaged)
            { engaged = true; readyAt = Time.time + initialAttackDelay; }
            if (seesPlayer && delta.sqrMagnitude <= AttackRange * AttackRange && Time.time >= readyAt)
            {
                BeginWindup(target);
                return;
            }
            Vector2 destination;
            if (courtyard)
                destination = seesPlayer ? target : courtyard.IsVillageJourney ? origin : courtyard.RouteViaBridge(body.position, target);
            else if (seesPlayer)
                destination = origin + Vector2.ClampMagnitude(target - origin, patrolRadius + 1.5f);
            else
                destination = NextRoamDestination();

            Vector2 step = destination - body.position;
            if (Village)
            {
                if (seesPlayer && delta.magnitude < 4.6f)
                {
                    if (Time.time >= switchAt) { side = -side; switchAt = Time.time + 1.25f; }
                    step = Vector2.Perpendicular(delta.normalized) * side +
                        delta.normalized * Mathf.Clamp(delta.magnitude - 3.3f, -1f, 1f);
                }
                step = Steer(step);
            }
            else if (seesPlayer && delta.sqrMagnitude <= 1.5f * 1.5f) step = Vector2.zero;
            if (Mathf.Abs(step.x) > .07f) sprite.flipX = step.x < 0f;
            body.linearVelocity = Vector2.ClampMagnitude(step * 4f, Village ? moveSpeed * 1.48f : moveSpeed);
            AnimateCardinalMotion(body.linearVelocity);
        }

        private Vector2 Steer(Vector2 step)
        {
            Vector2 forward = step.normalized;
            if (PathOpen(forward)) return step;
            Vector2 tangent = Vector2.Perpendicular(forward) * side;
            if (PathOpen(tangent)) return tangent;
            if (PathOpen(-tangent)) return -tangent;
            return -forward;
        }

        private readonly RaycastHit2D[] obstacles = new RaycastHit2D[12];
        private bool PathOpen(Vector2 direction)
        {
            int count = body.Cast(direction, new ContactFilter2D { useTriggers = false }, obstacles, .24f);
            for (int i = 0; i < count; i++)
                if (Vector2.Dot(obstacles[i].normal, direction) < -.05f) return false;
            return true;
        }

        private Vector2 NextRoamDestination()
        {
            if (patrolRoute != null && patrolRoute.Length > 1)
            {
                Vector2 wp = patrolRoute[routeIndex];
                if (Village && Time.time >= patrolDeadline)
                {
                    patrolDeadline = Time.time + 4f;
                    routeIndex = (routeIndex + 1) % patrolRoute.Length;
                    return patrolRoute[routeIndex];
                }
                if ((wp - body.position).sqrMagnitude < .2f * .2f ||
                    !CombatSight.IsClear(body.position, wp, gameObject, gameObject))
                {
                    routeIndex = (routeIndex + 1) % patrolRoute.Length;
                    patrolDeadline = Time.time + 4f;
                }
                return patrolRoute[routeIndex];
            }

            if ((roamTarget - body.position).sqrMagnitude < .22f * .22f || Time.time >= nextRoamPickAt ||
                !CombatSight.IsClear(body.position, roamTarget, gameObject, gameObject))
            {
                // Pick a clear cardinal direction (East / West / North / South) within patrolRadius
                int start = Random.Range(0, CardinalDirs.Length);
                roamTarget = origin;
                for (int i = 0; i < CardinalDirs.Length; i++)
                {
                    Vector2 dir = CardinalDirs[(start + i) % CardinalDirs.Length];
                    float dist = Random.Range(1.8f, Mathf.Max(2.2f, patrolRadius));
                    Vector2 candidate = origin + dir * dist;
                    if (CombatSight.IsClear(body.position, candidate, gameObject, gameObject))
                    {
                        roamTarget = candidate;
                        break;
                    }
                }
                nextRoamPickAt = Time.time + Random.Range(2.4f, 4.2f);
            }
            return roamTarget;
        }

        private void AnimateCardinalMotion(Vector2 vel)
        {
            bool moving = vel.sqrMagnitude > .12f;
            sprite.sprite = movementSprite && moving && Mathf.FloorToInt(Time.time * 7f) % 2 == 0 ? movementSprite : idleSprite;
            if (!moving)
            {
                if (sprite.transform != transform) sprite.transform.localPosition = spriteBaseLocalPos;
                sprite.transform.localRotation = Quaternion.identity;
                return;
            }
            // Cardinal movement action: vertical bob when walking N/S, brisk lean when walking E/W
            bool vertical = Mathf.Abs(vel.y) > Mathf.Abs(vel.x);
            float bob = Mathf.Sin(Time.time * 10f) * (vertical ? .09f : .05f);
            float tilt = vertical ? Mathf.Sin(Time.time * 8f) * 4f : (vel.x > 0f ? -6f : 6f);
            if (sprite.transform != transform) sprite.transform.localPosition = spriteBaseLocalPos + new Vector3(0f, bob, 0f);
            sprite.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }

        private void BeginWindup(Vector2 target)
        {
            health.Group?.Begin();
            body.linearVelocity = Vector2.zero;
            aim = target;
            Face(target - body.position);
            skill = pattern != null ? pattern[sequence % pattern.Length] : Skill.Shot;
            strikeAt = Time.time + (Village ? skill == Skill.Ice ? .62f : .36f : WindupSeconds);
            if (Village || courtyard)
                attackWarning.color = skill == Skill.Ice ? new Color(.72f,.9f,1f) :
                    skill == Skill.Spray ? Color.cyan : new Color(1f,.64f,.25f);
            CombatFeedback.Warning();
            attackWarning.transform.position = aim;
            attackWarning.enabled = true;
            if (movementSprite) sprite.sprite = movementSprite;
        }

        private void Fire()
        {
            CancelWindup();
            sequence++;
            readyAt = Time.time + (Village ? recovery : 1.8f);
            castingUntil = Time.time + (Village ? .1f : .26f);
            if (windupSprite) sprite.sprite = windupSprite;
            boltDirection = (aim - body.position).normalized;
            if (boltDirection.sqrMagnitude <= .01f) boltDirection = sprite.flipX ? Vector2.left : Vector2.right;
            boltDistanceRemaining = Village ? 7f : BoltRange;
            waterBolt.color = skill == Skill.Ice ? new Color(.68f, .87f, 1f) : boltColor;
            Launch(waterBolt, boltDirection);
            if (skill != Skill.Spray) return;
            for (int i = 0; i < fan.Length; i++)
            {
                if (!fan[i]) fan[i] = Instantiate(waterBolt, waterBolt.transform.parent);
                fanDirections[i] = Quaternion.Euler(0, 0, i == 0 ? -19f : 19f) * boltDirection;
                Launch(fan[i], fanDirections[i]);
            }
        }

        private void Launch(SpriteRenderer jet, Vector2 direction)
        {
            jet.transform.position = body.position;
            jet.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            jet.enabled = true;
        }

        private void AdvanceBolt()
        {
            float distance = Mathf.Min((Village ? jetSpeed : BoltSpeed) * Time.fixedDeltaTime, boltDistanceRemaining);
            AdvanceJet(waterBolt, boltDirection, distance);
            if (skill == Skill.Spray)
                for (int i = 0; i < fan.Length; i++) AdvanceJet(fan[i], fanDirections[i], distance);
            boltDistanceRemaining -= distance;
            if (boltDistanceRemaining <= 0f) ClearShots();
        }

        private void AdvanceJet(SpriteRenderer jet, Vector2 direction, float distance)
        {
            if (!jet.enabled) return;
            Vector2 start = jet.transform.position;
            var blockage = FindBoltImpact(start, direction, distance);
            if (!blockage)
            {
                jet.transform.position = start + direction * distance;
                return;
            }
            jet.enabled = false;
            if (blockage.GetComponentInParent<PlayerController>() != player) return;
            int before = playerStats.currentHP;
            playerStats.TakeDamage(power, direction, 2.5f, water: true);
            if (playerStats.currentHP >= before || playerStats.currentHP <= 0) return;
            HitEffect.Create(player.transform.position, Color.cyan, false);
            if (skill == Skill.Ice) player.FreezeByWater();
            if (skill == Skill.Spray) ClearShots();
        }

        private Collider2D FindBoltImpact(Vector2 start, Vector2 direction, float distance)
        {
            Collider2D closest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var hit in Physics2D.CircleCastAll(start, BoltRadius, direction, distance))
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
            ClearShots();
            defeatedAt = Time.time;
            respawnAt = defeatedAt + respawnDelay;
            if (defeatedSprite) sprite.sprite = defeatedSprite;
            if (TryGetComponent<SealGuardian>(out var sealGuardian)) sealGuardian.DropSeal();
            var inventory = playerStats ? playerStats.GetComponent<FieldInventory>() : FindAnyObjectByType<FieldInventory>();
            FieldLoot.RollShard(inventory, body.position);
            if (inventory) FieldLoot.Drop(inventory, body.position, ScarecrowPatrol.FieldRewardGold, inventory.RollGearDrop(Village ? ScarecrowPatrol.FieldGearDropChance : .55f), FieldForager.DefaultLootSprite);
        }
    }
}
