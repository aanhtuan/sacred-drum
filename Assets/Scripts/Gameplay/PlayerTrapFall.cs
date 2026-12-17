using System.Collections;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerController))]
    public sealed class PlayerTrapFall : MonoBehaviour
    {
        private const float DropTime = .43f;
        private const int FieldTrapDamage = 20;
        private PlayerController player;
        private Rigidbody2D body;
        private Collider2D feet;
        private SpriteRenderer visual;
        private PlayerHealth fieldHealth;
        private PlayerHealthAndScore wellHealth;
        private Vector3 originalScale;
        private bool falling;
        private bool HasDied => (fieldHealth && fieldHealth.IsDead) || (wellHealth && wellHealth.currentHP <= 0);

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            body = GetComponent<Rigidbody2D>();
            feet = GetComponent<Collider2D>();
            visual = GetComponentInChildren<SpriteRenderer>();
            fieldHealth = GetComponent<PlayerHealth>();
            wellHealth = GetComponent<PlayerHealthAndScore>();
        }

        internal bool Begin(Vector2 pit, Vector2 safeFeet)
        {
            if (falling || !player.CanControl) return false;
            StartCoroutine(Drop(pit, safeFeet));
            return true;
        }

        private IEnumerator Drop(Vector2 pit, Vector2 safeFeet)
        {
            falling = true;
            player.StopFor(DropTime + .15f);
            Vector2 origin = body.position;
            Vector2 offset = (Vector2)feet.bounds.center - origin;
            if (visual) originalScale = visual.transform.localScale;
            bool rootSprite = visual && visual.transform == transform;
            for (float time = 0; time < DropTime; time += Time.deltaTime)
            {
                if (HasDied)
                {
                    RestoreSprite();
                    yield break;
                }
                float progress = Mathf.SmoothStep(0f, 1f, time / DropTime);
                body.position = Vector2.Lerp(origin, pit - offset, progress);
                if (visual && !rootSprite) visual.transform.localScale = originalScale * Mathf.Lerp(1f, .12f, progress);
                if (visual && progress > .8f) visual.enabled = false;
                yield return null;
            }

            RestoreSprite();
            body.position = pit - offset;
            transform.position = body.position;
            Physics2D.SyncTransforms();
            Damage(player, Vector2.zero, 27);
            if (HasDied) yield break;
            body.position = safeFeet - offset;
            transform.position = body.position;
            player.ClearMotion();
            Physics2D.SyncTransforms();
        }

        private void OnDisable()
        {
            if (falling) RestoreSprite();
        }

        private void RestoreSprite()
        {
            falling = false;
            if (!visual) return;
            if (visual.transform != transform) visual.transform.localScale = originalScale;
            visual.enabled = true;
        }

        internal static bool Damage(PlayerController target, Vector2 recoil, int wellDamage)
        {
            if (target.TryGetComponent<PlayerHealth>(out var health))
            {
                float before = health.HealthRemaining;
                health.TakeDamage(FieldTrapDamage, recoil);
                return health.HealthRemaining < before;
            }
            if (!target.TryGetComponent<PlayerHealthAndScore>(out var stats)) return false;
            int previous = stats.currentHP;
            stats.TakeDamage(wellDamage, recoil, 2.4f);
            return stats.currentHP < previous;
        }

        internal static void HitFieldHazard(PlayerController target, int damage, Vector2 recoil)
        {
            if (!target || !target.CanControl) return;
            if (target.TryGetComponent<PlayerHealth>(out var health)) health.TakeDamage(damage, recoil);
            else target.GetComponent<PlayerHealthAndScore>()?.TakeDamage(damage, recoil, 2.4f);
        }

        internal static bool TryKill(PlayerController target)
        {
            if (!target || !target.CanControl) return false;
            if (target.TryGetComponent<PlayerHealth>(out var field)) return field.TriggerFatalTrap();
            return target.TryGetComponent<PlayerHealthAndScore>(out var well) && well.TriggerFatalTrap();
        }
    }
}
