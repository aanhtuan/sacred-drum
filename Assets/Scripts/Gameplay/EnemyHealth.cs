using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [RequireComponent(typeof(DamageFlash), typeof(Rigidbody2D))]
    public sealed class EnemyHealth : MonoBehaviour
    {
        [SerializeField] private int maxHealth = 3;
        private float hurtUntil;
        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsDead => CurrentHealth <= 0;
        public bool IsHurt => Time.time < hurtUntil;
        public event Action Died;
        private void Awake() => CurrentHealth = maxHealth;
        public void TakeDamage(int amount, Vector2 direction)
        {
            if (IsDead || amount <= 0) return;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            hurtUntil = Time.time + .25f;
            GetComponent<DamageFlash>().Flash();
            GetComponent<Rigidbody2D>().linearVelocity = direction.normalized * 3;
            HitEffect.Create(transform.position + Vector3.up * .4f, new Color(.9f, .72f, .32f), true);
            var visual = GetComponent<ScarecrowIdleVariation>();
            if (visual != null) visual.Preview(IsDead ? "Die" : "Hurt", ScarecrowIdleVariation.Facing.Down);
            if (!IsDead) return;
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
            Died?.Invoke();
            Destroy(gameObject, 1.1f);
        }
    }
}
