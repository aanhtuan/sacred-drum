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
        private bool pendingImpact;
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
            if (!controller.CanControl || Time.time < nextAttackTime || controller.IsStunned || controller.IsCrouching) return false;
            attackDirection = controller.LastFacingDirection;
            pendingImpact = true;
            float rate = inventory ? inventory.AttackRate : 1f;
            float duration = visual && visual.isActiveAndEnabled ? visual.Attack(attackDirection, rate) : 0f;
            nextAttackTime = Time.time + Mathf.Max(attackCooldown / rate, duration);
            if (duration <= 0f) StartCoroutine(FallbackImpact(rate));
            return true;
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
            AttackArc.Create(origin, direction, false);
            FieldItem weapon = inventory ? inventory.Weapon : FieldItem.WoodStaff;
            bool spear = weapon == FieldItem.BronzeSpear;
            float radius = weapon switch
            {
                FieldItem.SealHammer => 1.15f,
                FieldItem.IronSword => .9f,
                _ => .65f
            };
            Vector2 center = origin + direction * attackDistance;
            var contacts = spear
                ? Physics2D.OverlapBoxAll(origin + direction * 1.12f, new Vector2(2.24f, .68f),
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg)
                : Physics2D.OverlapCircleAll(center, radius);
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
                if (!CombatSight.IsClear(origin, collider.bounds.center, gameObject, core ? core.gameObject : target.gameObject)) continue;
                if (core ? !cores.Add(core) : !hit.Add(target)) continue;
                float stagger = 0;
                float damage = inventory ? inventory.StaffStrike(Random.value, out stagger) : FieldStaffDamage;
                bool critical = stagger > 0;
                if (!core && weapon == FieldItem.SealHammer && !target.IsBoss) stagger = .5f;
                float dealt;
                if (core)
                {
                    if (inventory) bonus = inventory.FifthHitBonus();
                    dealt = core.Strike(damage + bonus);
                }
                else
                {
                    dealt = target.TakeStaffDamage(damage, direction, stagger, inventory ? inventory.Pierce : 0,
                        push: weapon == FieldItem.BronzeStaff ? 5f : 3f);
                    if (dealt > 0 && inventory)
                    {
                        inventory.OnWeaponHit(target, critical);
                        if (!connected) bonus = inventory.FifthHitBonus();
                    }
                }
                if (dealt <= 0) continue;
                connected = true;
                if (critical) HitEffect.Create(collider.bounds.center, new Color(.82f, .48f, 1f), false);
                if (inventory && inventory.Lifesteal > 0)
                    inventory.HealPlayer(Mathf.Max(1f, dealt * inventory.Lifesteal));
                if (spear && hit.Count + cores.Count >= 3) break;
            }
            if (connected && inventory && cores.Count == 0) inventory.ReleaseWave(center, bonus);
        }
    }
}
