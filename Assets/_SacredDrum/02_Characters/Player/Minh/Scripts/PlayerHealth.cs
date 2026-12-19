using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    internal static class PlayerDamage
    {
        internal const float Immunity = .8f;

        internal static bool CanHit(PlayerController player, int damage, float protectedUntil) =>
            damage > 0 && Time.time >= protectedUntil && !GameplayFlow.IsFrozen && Level1Manager.CanPlay &&
            (!player || !player.IsDashing && !SafeZone.Contains(player.transform.position));

        internal static void React(PlayerController player, DamageFlash flash, Vector2 direction, bool absorbed)
        {
            if (!player) return;
            HitEffect.Create(player.transform.position + Vector3.up * .4f,
                absorbed ? Color.cyan : new Color(.85f, .12f, .15f), false);
            if (absorbed) return;
            if (direction.sqrMagnitude > .001f) player.KnockBack(direction);
            if (flash) flash.Flash(Immunity);
        }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(DamageFlash))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 100;
        private Rigidbody2D body;
        private DamageFlash flash;
        private PlayerController movement;
        private FieldInventory inventory;
        private Vector3 checkpoint;
        private float canTakeDamageAt;

        public bool IsDead => HealthRemaining <= 0f;
        public int MaxHealth => maxHealth + (inventory ? inventory.BonusHealth : 0);
        public int CurrentHealth => IsDead ? 0 : Mathf.Max(1, Mathf.RoundToInt(HealthRemaining));
        public float HealthRemaining { get; private set; }
        public Vector3 CheckpointPosition => checkpoint;
        public event Action<float, int> HealthChanged;
        public event Action<Vector3> Died;
        public event Action Respawned;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            flash = GetComponent<DamageFlash>();
            movement = GetComponent<PlayerController>();
            inventory = GetComponent<FieldInventory>();
            checkpoint = transform.position;
            HealthRemaining = MaxHealth;
        }

        public void TakeDamage(int amount) => TakeDamage(amount, Vector2.zero);

        public void TakeDamage(int amount, Vector2 direction)
        {
            if (IsDead || !PlayerDamage.CanHit(movement, amount, canTakeDamageAt)) return;
            float finalDamage = inventory ? inventory.ResolveDamage(amount, false) : amount;
            ApplyDamage(finalDamage, direction);
        }

        public bool TryHeal(float amount)
        {
            if (IsDead || amount <= 0 || HealthRemaining >= MaxHealth) return false;
            HealthRemaining = Mathf.Min(MaxHealth, HealthRemaining + amount);
            HealthChanged?.Invoke(HealthRemaining, MaxHealth);
            return true;
        }

        internal void RefreshMaxHealth(int oldMax)
        {
            // Keep fractional HP even below 1; rounding or flooring here would heal on re-equip.
            if (!IsDead) HealthRemaining = Mathf.Min(MaxHealth, (float)((double)HealthRemaining * MaxHealth / oldMax));
            HealthChanged?.Invoke(HealthRemaining, MaxHealth);
        }

        internal bool HeavyTrap()
        {
            int damage = Mathf.CeilToInt(MaxHealth * .5f);
            if (IsDead || !PlayerDamage.CanHit(movement, damage, canTakeDamageAt)) return false;
            TakeDamage(damage);
            return true;
        }

        internal void LoadHealth(float hp)
        {
            HealthRemaining = Mathf.Clamp(hp, .001f, MaxHealth);
            HealthChanged?.Invoke(HealthRemaining, MaxHealth);
        }

        private void ApplyDamage(float amount, Vector2 direction)
        {
            canTakeDamageAt = Time.time + PlayerDamage.Immunity;
            HealthRemaining = inventory ? inventory.AfterDamage(HealthRemaining - amount) : Mathf.Max(0, HealthRemaining - amount);
            HealthChanged?.Invoke(HealthRemaining, MaxHealth);
            if (!IsDead) { PlayerDamage.React(movement, flash, direction, amount <= 0); return; }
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
            HealthRemaining = MaxHealth;
            canTakeDamageAt = Time.time + CheckpointRest.RespawnProtection;
            flash.Flash(CheckpointRest.RespawnProtection);
            Physics2D.SyncTransforms();
            HealthChanged?.Invoke(HealthRemaining, MaxHealth);
            Respawned?.Invoke();
        }
    }
}
