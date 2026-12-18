using UnityEngine;
using System.Collections.Generic;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(EnemyHealth))]
    public sealed class ScarecrowPatrol : MonoBehaviour
    {
        public const int FieldMaxHealth = 75;
        public const int FieldRewardGold = 24;
        internal const int FieldClawDamage = 14;
        internal const float FieldGearDropChance = .6f;
        [SerializeField] private Vector2[] patrolPoints;
        [SerializeField] private float patrolSpeed = 1.2f;
        [SerializeField] private float sightRange = 4f;
        [SerializeField] private float chaseSeconds = 3f;
        [SerializeField] private float attackRange = 1.15f;
        [SerializeField] private DinhLangEncounter courtyard;
        [SerializeField] private PlayerHealthAndScore courtyardPlayer;
        [SerializeField, Min(1)] private int courtyardDamage = 16;
        private Rigidbody2D body;
        private EnemyHealth health;
        private PlayerHealth player;
        private FieldInventory inventory;
        private ScarecrowIdleVariation visual;
        private ScarecrowIdleVariation.Facing facing;
        private Vector2 home;
        private Vector2 noise;
        private Vector2 lastSeenPosition;
        private Vector2 attackDirection;
        private int point;
        private Vector2[] worldRoute;
        private Vector2 safetyTarget;
        private bool escaping;
        private float pausedUntil;
        private readonly List<Vector2> path = new List<Vector2>(128);
        private int pathPoint;
        private Vector2 pathGoal;
        private float nextPathTime;
        private int pathVersion = -1;
        private PlayerStealth stealth;
        public void SetRoute(Vector2[] route)
        {
            worldRoute = route;
            if (route != null && route.Length > 0) home = route[0];
            point = 0;
            chaseUntil = investigateUntil = 0;
            attacking = escaping = false;
            path.Clear();
            pathVersion = -1;
            nextPathTime = 0;
        }
        public void MoveToSafety(Vector2 target)
        {
            if (!escaping || (safetyTarget - target).sqrMagnitude > .01f) pathVersion = -1;
            safetyTarget = target;
            escaping = true;
            attacking = false;
        }
        public void PauseFor(float seconds)
        {
            pausedUntil = Time.time + seconds;
            attacking = false;
            if (body != null) body.linearVelocity = Vector2.zero;
        }
        private float chaseUntil;
        private float investigateUntil;
        private float impactAt;
        private float nextAttack;
        private bool attacking;
        private bool archer, spread, shooting;
        private float nextShot;

        internal void EnableStraw(bool fan)
        {
            archer = true;
            spread = fan;
            sightRange = 6f;
            patrolSpeed = 1.65f;
        }

        private float recoveryUntil;
        public bool IsCommitted => attacking;
        public bool IsRecovering => Time.time < recoveryUntil;
        public void CancelAttack() => attacking = false;
        public void ResetForRetry()
        {
            if (worldRoute != null && worldRoute.Length > 0 && MapNavigation.Instance &&
                MapNavigation.IsSolid(MapNavigation.Instance.Walls, MapNavigation.Instance.Walls.WorldToCell(transform.position)))
            { transform.position = worldRoute[0]; body.position = worldRoute[0]; }
            attacking = escaping = false;
            chaseUntil = investigateUntil = impactAt = nextAttack = recoveryUntil = pausedUntil = 0;
            point = 0;
            path.Clear(); pathVersion = -1; nextPathTime = 0;
            lastAction = null;
        }
        private string lastAction;
        private ScarecrowIdleVariation.Facing lastFacing;

        private void OnEnable() => ThrowingStone.NoiseCreated += HearNoise;
        private void OnDisable() => ThrowingStone.NoiseCreated -= HearNoise;
        private void OnDestroy() { if (health) health.Died -= DropFieldLoot; }
        private void Start()
        {
            body = GetComponent<Rigidbody2D>();
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            health = GetComponent<EnemyHealth>();
            visual = GetComponent<ScarecrowIdleVariation>();
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null)
            {
                stealth = player.GetComponent<PlayerStealth>();
                inventory = player.GetComponent<FieldInventory>();
            }
            if (!inventory && courtyardPlayer != null) inventory = courtyardPlayer.GetComponent<FieldInventory>();
            if (health != null) health.Died += DropFieldLoot;
            if (worldRoute == null || worldRoute.Length == 0) home = body.position;
            if (patrolPoints == null || patrolPoints.Length == 0) patrolPoints = new[] { Vector2.zero, Vector2.right * 2 };
        }
        private void DropFieldLoot()
        {
            if (!inventory) inventory = FindAnyObjectByType<FieldInventory>();
            if (!inventory) return;
            FieldLoot.RollShard(inventory, body.position);
            FieldLoot.Drop(inventory, body.position, FieldRewardGold, inventory.RollGearDrop(FieldGearDropChance), FieldForager.DefaultLootSprite);
        }
        private void FixedUpdate()
        {
            if (health.IsDead) { body.linearVelocity = Vector2.zero; return; }
            if (courtyard ? !courtyard.GuardsCanAttack : !Level1Manager.CanPlay)
            { body.linearVelocity = Vector2.zero; attacking = false; Play("Idle"); return; }
            if (Time.time < pausedUntil) { body.linearVelocity = Vector2.zero; return; }
            if (health.IsStaggered) { CancelAttack(); body.linearVelocity = Vector2.zero; Play("Idle"); return; }
            Transform targetPlayer = courtyard ? (courtyardPlayer ? courtyardPlayer.transform : null) : (player ? player.transform : null);
            if (!targetPlayer) return;
            Vector2 delta = (Vector2)targetPlayer.position - body.position;
            bool playerSafe = courtyard ? courtyardPlayer.currentHP <= 0 : player.IsDead || SafeZone.Contains(targetPlayer.position);
            if (playerSafe) { chaseUntil = 0; attacking = false; }
            bool visible = !playerSafe && !escaping && (stealth == null || !stealth.IsHidden) && delta.magnitude < sightRange
                && CombatSight.IsClear(body.position, targetPlayer.position, gameObject, targetPlayer.gameObject);
            if (visible)
            {
                health.Group?.Begin();
                lastSeenPosition = targetPlayer.position;
                chaseUntil = Time.time + chaseSeconds;
            }
            if (attacking)
            {
                body.linearVelocity = Vector2.zero;
                if (Time.time < impactAt) return;
                attacking = false;
                recoveryUntil = Time.time + .65f;
                if (shooting)
                {
                    if (!playerSafe) StrawDart.Fire(body.position + Vector2.up * .26f, attackDirection, spread);
                    return;
                }
                AttackArc.Create(transform.position + Vector3.up * .3f, attackDirection, true);
                if (delta.magnitude <= attackRange + .15f && Vector2.Dot(delta.normalized, attackDirection) > .4f
                    && CombatSight.IsClear(body.position, targetPlayer.position, gameObject, targetPlayer.gameObject))
                {
                    if (courtyard) courtyardPlayer.TakeDamage(courtyardDamage, attackDirection, 2.4f);
                    else player.TakeDamage(FieldClawDamage, attackDirection);
                }
                return;
            }
            if (Time.time < recoveryUntil) { body.linearVelocity = Vector2.zero; Play("Idle"); return; }
            if (health.IsHurt)
            {
                lastAction = null;
                if (!health.ApplyRecoil()) body.linearVelocity = Vector2.zero;
                return;
            }
            // Patrol origins move with the map; they must not make nearby players invisible.
            bool chasing = courtyard ? !playerSafe && (!courtyard.IsVillageJourney || visible) : Time.time < chaseUntil;
            bool ranged = archer && delta.magnitude > 1.65f && Time.time >= nextShot;
            if (!escaping && chasing && visible && (delta.magnitude <= attackRange || ranged) && Time.time >= nextAttack)
            {
                shooting = ranged;
                if (shooting) nextShot = Time.time + (spread ? 3.6f : 2.6f);
                attackDirection = delta.normalized;
                Face(attackDirection);
                Play("Attack");
                CombatFeedback.Warning();
                attacking = true;
                impactAt = Time.time + (shooting ? .55f : .35f);
                nextAttack = Time.time + 1.15f;
                body.linearVelocity = Vector2.zero;
                return;
            }
            if (chasing && visible && delta.magnitude <= attackRange * .92f)
            {
                body.linearVelocity = Vector2.zero;
                Face(delta);
                Play("Idle");
                return;
            }
            Vector2[] route = worldRoute;
            Vector2 patrolTarget = route != null && route.Length > 0 ? route[point] : home + patrolPoints[point];
            Vector2 target = escaping ? safetyTarget : chasing ? (courtyard ? (Vector2)targetPlayer.position : lastSeenPosition) :
                Time.time < investigateUntil ? noise : patrolTarget;
            if (courtyard && chasing && !visible) target = courtyard.RouteViaBridge(body.position, target);
            if (Vector2.Distance(target, body.position) < .1f)
            {
                if (escaping) { escaping = false; body.linearVelocity = Vector2.zero; return; }
                if (chasing || Time.time < investigateUntil) { body.linearVelocity = Vector2.zero; Play("Idle"); return; }
                point = (point + 1) % (route != null && route.Length > 0 ? route.Length : patrolPoints.Length);
                target = route != null && route.Length > 0 ? route[point] : home + patrolPoints[point];
                pathVersion = -1;
            }
            MoveTo(target, patrolSpeed * (chasing ? 1.25f : 1));
        }
        private void MoveTo(Vector2 target, float speed)
        {
            var navigation = courtyard ? null : MapNavigation.Instance;
            bool atStep = pathPoint >= path.Count || Vector2.Distance(body.position, path[pathPoint]) < .08f;
            bool goalChanged = (target - pathGoal).sqrMagnitude > .16f;
            // Keep the current segment until its end. Replanning mid-cell caused the old zigzag.
            if (navigation != null && (pathVersion != navigation.Version ||
                (atStep && Time.time >= nextPathTime && (goalChanged || pathPoint >= path.Count))))
            {
                navigation.FindPath(body.position, target, path, true);
                pathPoint = 0;
                pathGoal = target;
                pathVersion = navigation.Version;
                nextPathTime = Time.time + .35f;
            }
            Vector2 destination = target;
            if (navigation != null)
            {
                while (pathPoint < path.Count && Vector2.Distance(body.position, path[pathPoint]) < .08f) pathPoint++;
                if (pathPoint >= path.Count) { body.linearVelocity = Vector2.zero; Play("Idle"); return; }
                destination = path[pathPoint];
            }
            Vector2 direction = destination - body.position;
            Vector2 velocity = direction.normalized * speed;
            velocity = Vector2.MoveTowards(body.linearVelocity, velocity, 10 * Time.fixedDeltaTime);
            // Never overshoot a waypoint, even when physics catches up after a slow frame.
            if (velocity.magnitude * Time.fixedDeltaTime > direction.magnitude) velocity = direction / Time.fixedDeltaTime;
            body.linearVelocity = velocity;
            if (velocity.sqrMagnitude > .01f) { Face(velocity); Play("Walk"); }
        }
        private void Face(Vector2 direction)
        {
            facing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x > 0 ? ScarecrowIdleVariation.Facing.Right : ScarecrowIdleVariation.Facing.Left)
                : (direction.y > 0 ? ScarecrowIdleVariation.Facing.Up : ScarecrowIdleVariation.Facing.Down);
        }
        private void Play(string action)
        {
            if (lastAction == action && lastFacing == facing) return;
            lastAction = action;
            lastFacing = facing;
            if (visual != null) visual.Preview(action, facing);
        }
        private void HearNoise(Vector3 position)
        {
            if (!health || health.IsDead) return;
            if (Vector2.Distance(transform.position, position) > sightRange * 1.5f) return;
            noise = position;
            investigateUntil = Time.time + chaseSeconds;
            chaseUntil = 0;
        }
    }
}
