using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private float attackCooldown = .65f;
        [SerializeField] private float attackDistance = .75f;
        private PlayerController controller;
        private float nextAttackTime;
        private void Awake() => controller = GetComponent<PlayerController>();
        private void LateUpdate()
        {
            bool pressed = controller.AttackPressed || (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame);
            if (pressed) TryAttack();
        }
        public bool TryAttack()
        {
            if (!controller.CanControl || Time.time < nextAttackTime || controller.IsStunned || controller.IsCrouching) return false;
            nextAttackTime = Time.time + attackCooldown;
            GetComponent<MinhSpriteAnimation>()?.Attack();
            StartCoroutine(Swing(controller.LastFacingDirection));
            return true;
        }
        public void ResetAttack()
        {
            StopAllCoroutines();
            nextAttackTime = 0;
        }
        private IEnumerator Swing(Vector2 direction)
        {
            yield return new WaitForSeconds(.18f);
            if (!controller.CanControl || controller.IsStunned) yield break;
            Vector2 origin = (Vector2)transform.position + Vector2.up * .3f;
            AttackArc.Create(origin, direction, false);
            var hit = new HashSet<EnemyHealth>();
            foreach (var collider in Physics2D.OverlapCircleAll(origin + direction * attackDistance, .65f))
            {
                var health = collider.GetComponentInParent<EnemyHealth>();
                if (health == null || !hit.Add(health)) continue;
                if (!CombatSight.IsClear(origin, collider.bounds.center, gameObject, health.gameObject)) continue;
                health.TakeDamage(1, direction);
            }
        }
    }
}
