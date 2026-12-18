using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        public const int FieldStaffDamage = 15;
        [SerializeField] private float attackCooldown = .65f;
        [SerializeField] private float attackDistance = .75f;
        private PlayerController controller;
        private MinhSpriteAnimation visual;
        private FieldInventory inventory;

        private float nextAttackTime;
        private Vector2 attackDirection;
        private bool pendingImpact, spin;
        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            visual = GetComponent<MinhSpriteAnimation>();
            inventory = GetComponent<FieldInventory>();

        }
        private void Start()
        {
            if (!inventory) inventory = GetComponent<FieldInventory>();
        }
        private void LateUpdate()
        {
            bool pressed = controller.AttackPressed || (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame);
            if (pressed) TryAttack();
        }
        public bool TryAttack()
        {
            if (!controller.CanControl || controller.IsAirborne || controller.IsDashing || Time.time < nextAttackTime || controller.IsStunned || controller.IsCrouching) return false;
            attackDirection = AimAtOpponent(controller.LastFacingDirection, out var contact);
            controller.FaceAttack(attackDirection);
            pendingImpact = true;
            float rate = inventory ? inventory.AttackRate : 1f;
            float duration = visual && visual.isActiveAndEnabled ? visual.Attack(attackDirection, rate, contact) : 0f;
            spin = duration > 0 && TryGetComponent<MinhEquipmentVisual>(out var equipment) && equipment.IsSpin;
            nextAttackTime = Time.time + Mathf.Max(attackCooldown / rate, duration);
            if (duration <= 0f) StartCoroutine(FallbackImpact(rate));
            return true;
        }
        // Lock a nearby visible target at wind-up. Damage still requires contact at StaffImpact.
        private Vector2 AimAtOpponent(Vector2 facing, out Vector2? contact)
        {
            contact = null;
            Vector2 origin = (Vector2)transform.position + Vector2.up * .3f;
            Vector2 aim = facing;
            float best = float.NegativeInfinity;
            EnemyHealth opponent = null;
            foreach (var hit in Physics2D.OverlapCircleAll(origin, attackDistance + .9f))
            {
                var core = hit.GetComponentInParent<BossWeakPoint>();
                var enemy = hit.GetComponentInParent<EnemyHealth>();
                if (core ? !core.Exposed : !enemy || enemy.IsDead) continue;
                Vector2 offset = (Vector2)hit.bounds.center - origin;
                if (offset.sqrMagnitude < .001f) continue;
                float alignment = Vector2.Dot(facing, offset.normalized);
                if (controller.MoveInput.sqrMagnitude > .01f && alignment < .35f) continue;
                float score = alignment - Vector2.Distance(origin, hit.ClosestPoint(origin));
                if (score <= best || !CombatSight.IsClear(origin, hit.bounds.center, gameObject,
                    core ? core.gameObject : enemy.gameObject)) continue;
                best = score;
                opponent = enemy;
                contact = transform.InverseTransformPoint(hit.bounds.center);
                aim = offset.normalized;
            }
            if (opponent)
            {
                float radius = opponent.TryGetComponent<DrumGuardianBoss>(out _) ? 1.9f :
                    opponent.TryGetComponent<FieldForager>(out _) ? .62f : 1.02f;
                controller.KeepDistance(opponent.transform, radius, .48f);
            }
            return aim;
        }

        public void ResetAttack()
        {
            StopAllCoroutines();
            pendingImpact = false;
            nextAttackTime = 0;
        }
        private void OnDisable() => ResetAttack();

        private IEnumerator FallbackImpact(float rate)
        {
            yield return new WaitForSeconds(.18f / rate);
            StaffImpact();
        }

        // Invoked by the StaffAttack clip on the first fully extended staff frame.
        public void StaffImpact()
        {
            if (!pendingImpact) return;
            pendingImpact = false;
            if (!isActiveAndEnabled || !controller.CanControl || controller.IsStunned) return;
            Vector2 direction = attackDirection;
            CombatFeedback.Swing();
            Vector2 origin = (Vector2)transform.position + Vector2.up * .3f;
            FieldItem weapon = inventory ? inventory.Weapon : FieldItem.WoodStaff;
            bool spear = weapon == FieldItem.BronzeSpear;
            bool hammer = weapon == FieldItem.SealHammer;
            float reach = attackDistance + (weapon switch
            {
                FieldItem.IronSword or FieldItem.WaterSword or FieldItem.SpiritSword => .9f,
                FieldItem.TwinBlades => .5f,
                _ => .65f
            });
            float halfAngle = spin ? 180f : weapon switch
            {
                FieldItem.WoodStaff or FieldItem.BronzeStaff => 48f,
                FieldItem.TwinBlades => 80f,
                _ => 67f
            };
            Vector2 center = origin + direction * attackDistance;
            AttackArc.Create(hammer ? center : origin, direction, false,
                spear ? 2.24f : hammer ? 1.15f : reach, spear ? 0 : hammer ? 180 : halfAngle);
            var contacts = spear
                ? Physics2D.OverlapBoxAll(origin + direction * 1.12f, new Vector2(2.24f, .68f),
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg)
                : Physics2D.OverlapCircleAll(hammer ? center : origin, hammer ? 1.15f : reach);
            if (spear) System.Array.Sort(contacts, (a, b) =>
                (a.bounds.center - (Vector3)origin).sqrMagnitude.CompareTo((b.bounds.center - (Vector3)origin).sqrMagnitude));
            var hit = new HashSet<EnemyHealth>();
            var cores = new HashSet<BossWeakPoint>();
            bool connected = false;
            float bonus = 0;
            foreach (var collider in contacts)
            {
                var core = collider.GetComponentInParent<BossWeakPoint>();
                var target = collider.GetComponentInParent<EnemyHealth>();
                if (core ? !core.Exposed : !target || target.IsDead) continue;
                if (!spear && !hammer)
                {
                    Vector2 offset = (Vector2)collider.bounds.center - origin;
                    float angle = Vector2.SignedAngle(direction, offset);
                    if (Mathf.Abs(angle) > halfAngle)
                    {
                        Vector2 edge = Quaternion.Euler(0, 0, Mathf.Sign(angle) * halfAngle) * direction;
                        Vector2 near = origin + edge * Mathf.Clamp(Vector2.Dot(offset, edge), 0, reach);
                        if (!collider.OverlapPoint(near)) continue;
                    }
                }
                if (!CombatSight.IsClear(origin, collider.bounds.center, gameObject, core ? core.gameObject : target.gameObject)) continue;
                if (core ? !cores.Add(core) : !hit.Add(target)) continue;
                float stagger = 0;
                float damage = inventory ? inventory.StaffStrike(Random.value, out stagger) : FieldStaffDamage;
                bool critical = stagger > 0;
                if (!core && weapon == FieldItem.SealHammer && !target.IsBoss) stagger = .5f;
                float dealt;
                if (core) dealt = core.Strike(damage);
                else
                {
                    Vector2 pushDirection = spin ? ((Vector2)collider.bounds.center - origin).normalized : direction;
                    dealt = target.TakeStaffDamage(damage, pushDirection, stagger, inventory ? inventory.Pierce : 0,
                        push: weapon == FieldItem.BronzeStaff ? 5f : 3f);
                }
                if (dealt <= 0) continue;
                if (inventory)
                {
                    if (core && core.Exposed) core.React(stagger, inventory.FangPoison(critical));
                    else if (target && !target.IsDead) inventory.OnWeaponHit(target, critical);
                    if (!connected) bonus = inventory.FifthHitBonus();
                }
                connected = true;
                if (critical) HitEffect.Create(collider.bounds.center, new Color(.82f, .48f, 1f), false);
                if (inventory && inventory.Lifesteal > 0)
                    inventory.HealPlayer(dealt * inventory.Lifesteal);
                if (spear && hit.Count + cores.Count >= 3) break;
            }
            if (connected && inventory) inventory.ReleaseWave(center, bonus);
        }
    }
}
