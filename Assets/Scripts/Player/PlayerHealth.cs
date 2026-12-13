using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(DamageFlash))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 3;
        [SerializeField, Min(0f)] private float damageCooldown = .8f;
        private Rigidbody2D body;
        private DamageFlash flash;
        private PlayerController movement;
        private Vector3 checkpoint;
        private float canTakeDamageAt;

        public bool IsDead => CurrentHealth <= 0;
        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public Vector3 CheckpointPosition => checkpoint;
        public event Action<int, int> HealthChanged;
        public event Action<Vector3> Died;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            flash = GetComponent<DamageFlash>();
            movement = GetComponent<PlayerController>();
            checkpoint = transform.position;
            CurrentHealth = maxHealth;
        }

        public void TakeDamage(int amount) => TakeDamage(amount, Vector2.zero);

        public void TakeDamage(int amount, Vector2 direction)
        {
            if (GameplayFlow.IsFrozen || IsDead || !Level1Manager.CanPlay || amount <= 0 || Time.time < canTakeDamageAt) return;
            if (SafeZone.Contains(transform.position)) return;
            ApplyDamage(amount, direction);
        }

        internal bool TriggerFatalTrap()
        {
            if (GameplayFlow.IsFrozen || IsDead || !Level1Manager.CanPlay) return false;
            ApplyDamage(CurrentHealth, Vector2.zero);
            return true;
        }

        private void ApplyDamage(int amount, Vector2 direction)
        {
            canTakeDamageAt = Time.time + damageCooldown;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            movement?.KnockBack(direction);
            HitEffect.Create(transform.position + Vector3.up * .4f, new Color(.85f, .12f, .15f), false);
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (!IsDead) { flash.Flash(damageCooldown); return; }
            movement?.ClearMotion();
            if (TryGetComponent<MinhSpriteAnimation>(out var animation)) animation.PlayDefeat();
            else flash.FadeOut(.6f);
            Died?.Invoke(transform.position);
        }

        public void SetCheckpoint(Vector3 position) => checkpoint = position;

        public void Respawn()
        {
            transform.position = checkpoint;
            body.position = checkpoint;
            body.linearVelocity = Vector2.zero;
            movement?.ClearMotion();
            GetComponent<PlayerCombat>()?.ResetAttack();
            GetComponent<PlayerStealth>()?.SetHidden(false);
            GetComponent<MinhSpriteAnimation>()?.ResetDefeat();
            CurrentHealth = maxHealth;
            canTakeDamageAt = Time.time + damageCooldown;
            flash.Flash(damageCooldown);
            Physics2D.SyncTransforms();
            HealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
