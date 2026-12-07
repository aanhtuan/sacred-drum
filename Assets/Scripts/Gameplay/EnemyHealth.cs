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
        public EncounterGroup Group { get; set; }
        public event Action Died;
        private void Awake() => CurrentHealth = maxHealth;
        public void ResetForRetry(Vector3 position)
        {
            CurrentHealth = maxHealth;
            hurtUntil = 0;
            transform.position = position;
            var body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            foreach (var shape in GetComponents<Collider2D>()) shape.enabled = true;
            GetComponent<DamageFlash>().ResetVisual();
            GetComponent<ScarecrowPatrol>()?.ResetForRetry();
            GetComponent<WaterSpiritGuard>()?.ResetForRetry();
            GetComponent<ScarecrowIdleVariation>()?.PreviewIdle();
        }
        public void TakeDamage(int amount, Vector2 direction)
        {
            if (IsDead || amount <= 0 || GameplayFlow.IsReading) return;
            Group?.Begin();
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            hurtUntil = Time.time + .25f;
            GetComponent<DamageFlash>().Flash();
            var patrol = GetComponent<ScarecrowPatrol>();
            bool committed = patrol && patrol.IsCommitted;
            GetComponent<Rigidbody2D>().linearVelocity = committed ? Vector2.zero : direction.normalized * 3;
            CombatFeedback.Impact(IsDead);
            HitEffect.Create(transform.position + Vector3.up * .4f, new Color(.9f, .72f, .32f), true);
            var visual = GetComponent<ScarecrowIdleVariation>();
            if (visual != null && (!committed || IsDead)) visual.Preview(IsDead ? "Die" : "Hurt", ScarecrowIdleVariation.Facing.Down);
            if (!IsDead) return;
            GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            foreach (var collider in GetComponents<Collider2D>()) collider.enabled = false;
            Died?.Invoke();
            if (!Group) Destroy(gameObject, 1.1f);
        }
    }
}
